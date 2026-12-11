Imports System.IO

''' <summary>
''' 启动器运行时缓存清理。
''' 图片缓存只按时间做过期判断，旧文件从不删除，长期使用会占满磁盘并拖慢目录枚举。
''' </summary>
Public Module ModCacheClean

    Private Const ImageCacheMaxBytes As Long = 300L * 1024 * 1024
    Private Const ImageCacheMaxDays As Integer = 7

    Private Const CacheTotalMaxBytes As Long = 32L * 1024 * 1024
    Private Const CacheMaxDays As Integer = 30

    ''' <summary>
    ''' 按总预算清理 PathTemp 下的各类缓存（HTTP、接口、启动器缓存等），超龄的直接删，超预算的按最旧淘汰。
    ''' </summary>
    Public Sub CleanRuntimeCaches()
        Try
            If Not Directory.Exists(PathTemp) Then Return
            Dim Skip As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"MyImage", "terracotta-port.json"}
            Dim Candidates As New List(Of FileInfo)
            Dim Total As Long = 0
            For Each SubDir As String In Directory.GetDirectories(PathTemp)
                If Skip.Contains(IO.Path.GetFileName(SubDir)) Then Continue For
                For Each F As String In Directory.GetFiles(SubDir, "*", SearchOption.AllDirectories)
                    Try
                        Dim Fi As New FileInfo(F)
                        Total += Fi.Length
                        Candidates.Add(Fi)
                    Catch
                    End Try
                Next
            Next
            If Candidates.Count = 0 Then Return
            Dim Expired As Date = Date.Now.AddDays(-CacheMaxDays)
            Dim Removed As Integer = 0
            Removed += RemoveWhere(Candidates, Total, Function(Fi) Fi.LastWriteTime < Expired)
            If Total > CacheTotalMaxBytes Then
                Removed += RemoveWhere(Candidates, Total, Function(Fi) True, CacheTotalMaxBytes)
            End If
            If Removed > 0 Then Logger.Info($"[缓存] 运行缓存清理完成，删除 {Removed} 个文件，当前 {Total / 1048576.0:0.0} MB")
        Catch ex As Exception
            Logger.Warn(ex, "清理运行缓存失败")
        End Try
    End Sub

    Private Function RemoveWhere(Files As List(Of FileInfo), ByRef Total As Long, Match As Func(Of FileInfo, Boolean), Optional Budget As Long = 0) As Integer
        Dim Removed As Integer = 0
        Dim Targets As List(Of FileInfo) = Files.Where(Match).OrderBy(Function(Fi) Fi.LastWriteTime).ToList()
        For Each Fi In Targets
            If Budget > 0 AndAlso Total <= Budget Then Exit For
            Try
                Total -= Fi.Length
                Fi.Delete()
                Files.Remove(Fi)
                Removed += 1
            Catch
            End Try
        Next
        Return Removed
    End Function

    Private Const WallpaperMaxBytes As Long = 350L * 1024 * 1024
    Private Const WallpaperMinDays As Integer = 3

    ''' <summary>
    ''' 内置视频壁纸体积过大时，删掉当前未使用且放置超过三天的文件；正在使用的和清单文件永远保留。
    ''' </summary>
    Public Sub CleanWallpapers()
        Try
            Dim Dir As String = ModWallpaperDefaults.WallpaperFolder
            If Not Directory.Exists(Dir) Then Return
            Dim Keep As String = Settings.Get(Of String)("UiBackgroundVideo")
            Dim KeepName As String = If(String.IsNullOrEmpty(Keep), "", IO.Path.GetFileName(Keep))
            Dim Files As New List(Of FileInfo)
            Dim Total As Long = 0
            For Each F As String In Directory.GetFiles(Dir)
                Dim Name As String = IO.Path.GetFileName(F)
                If Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) Then Continue For
                If Name = KeepName Then Continue For
                Try
                    Dim Fi As New FileInfo(F)
                    Total += Fi.Length
                    Files.Add(Fi)
                Catch
                End Try
            Next
            If Total <= WallpaperMaxBytes Then Return
            Dim Expired As Date = Date.Now.AddDays(-WallpaperMinDays)
            Dim Removed As Integer = 0
            Dim Freed As Long = 0
            For Each Fi In Files.Where(Function(F) F.LastWriteTime < Expired).OrderByDescending(Function(F) F.Length)
                If Total <= WallpaperMaxBytes Then Exit For
                Try
                    Freed += Fi.Length
                    Total -= Fi.Length
                    Fi.Delete()
                    Removed += 1
                Catch
                End Try
            Next
            If Removed > 0 Then Logger.Info($"[缓存] 清理未使用的视频壁纸 {Removed} 个，释放 {Freed / 1048576.0:0.0} MB")
        Catch ex As Exception
            Logger.Warn(ex, "清理视频壁纸失败")
        End Try
    End Sub

    ''' <summary>
    ''' 清理临时目录下的图片缓存：先删过期文件，再按总大小上限淘汰最旧的。
    ''' </summary>
    Public Sub CleanImageCache()
        Try
            Dim Dir As String = IO.Path.Combine(PathTemp, "MyImage")
            If Not Directory.Exists(Dir) Then Return
            Dim Files As New List(Of FileInfo)
            Dim Total As Long = 0
            Dim Expired As Date = Date.Now.AddDays(-ImageCacheMaxDays)
            For Each F As String In Directory.GetFiles(Dir)
                Try
                    Dim Fi As New FileInfo(F)
                    If Fi.LastWriteTime < Expired Then
                        Fi.Delete()
                        Continue For
                    End If
                    Total += Fi.Length
                    Files.Add(Fi)
                Catch
                End Try
            Next
            Dim Removed As Integer = 0
            If Total > ImageCacheMaxBytes Then
                Files.Sort(Function(A, B) A.LastWriteTime.CompareTo(B.LastWriteTime))
                For Each Fi In Files
                    If Total <= ImageCacheMaxBytes Then Exit For
                    Try
                        Total -= Fi.Length
                        Fi.Delete()
                        Removed += 1
                    Catch
                    End Try
                Next
            End If
            Logger.Info($"[缓存] 图片缓存清理完成，剩余 {Files.Count - Removed} 个文件，{Total / 1048576.0:0.0} MB")
        Catch ex As Exception
            Logger.Warn(ex, "清理图片缓存失败")
        End Try
    End Sub

    ''' <summary>
    ''' 清理下载临时文件与崩溃残留。
    ''' </summary>
    Public Sub CleanTempFiles()
        Try
            If Not Directory.Exists(PathTemp) Then Return
            Dim Removed As Integer = 0
            Dim Expired As Date = Date.Now.AddDays(-2)
            For Each F As String In Directory.GetFiles(PathTemp, "*.tmp")
                Try
                    Dim Fi As New FileInfo(F)
                    If Fi.LastWriteTime < Expired Then
                        Fi.Delete()
                        Removed += 1
                    End If
                Catch
                End Try
            Next
            If Removed > 0 Then Logger.Info($"[缓存] 清理临时文件 {Removed} 个")
        Catch ex As Exception
            Logger.Warn(ex, "清理临时文件失败")
        End Try
    End Sub

End Module
