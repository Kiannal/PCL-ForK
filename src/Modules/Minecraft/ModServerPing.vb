Imports System.IO
Imports System.Net.Sockets
Imports System.Text

''' <summary>
''' Minecraft 服务器列表 Ping（SLP 协议），用于显示在线人数、延迟、版本与 MOTD。
''' </summary>
Public Module ModServerPing

    Public Class PingInfo
        Public Property Success As Boolean = False
        Public Property LatencyMs As Long = -1
        Public Property PlayersOnline As Integer = -1
        Public Property PlayersMax As Integer = -1
        Public Property VersionName As String = ""
        Public Property Motd As String = ""
        Public Property ErrorText As String = ""
    End Class

    ''' <summary>
    ''' 探测一个服务器；失败时返回 Success=False 与原因，不抛异常。
    ''' </summary>
    Public Function Ping(Host As String, Optional Port As Integer = 25565, Optional TimeoutMs As Integer = 4000) As PingInfo
        Dim Result As New PingInfo
        Dim Started As Long = GetTimeMs()
        Try
            Using Client As New TcpClient()
                Dim ConnectTask = Client.ConnectAsync(Host, Port)
                If Not ConnectTask.Wait(TimeoutMs) Then
                    Result.ErrorText = "连接超时"
                    Return Result
                End If
                Client.ReceiveTimeout = TimeoutMs
                Using Stream As NetworkStream = Client.GetStream()
                    'Handshake：协议号 -1，next state 1
                    Dim Payload As New MemoryStream
                    WriteVarInt(Payload, 0)
                    WriteVarInt(Payload, &HFFFFFFFFL)
                    WriteString(Payload, Host)
                    Payload.WriteByte(CByte((Port >> 8) And &HFF))
                    Payload.WriteByte(CByte(Port And &HFF))
                    WriteVarInt(Payload, 1)
                    WritePacket(Stream, Payload.ToArray())
                    'Status Request
                    WritePacket(Stream, New Byte() {0})
                    '读取回复
                    Dim Length As Integer = ReadVarInt(Stream)
                    If Length <= 0 OrElse Length > 8 * 1024 * 1024 Then
                        Result.ErrorText = "返回长度异常"
                        Return Result
                    End If
                    Dim Buffer(Length - 1) As Byte
                    Dim Read As Integer = 0
                    While Read < Length
                        Dim Got As Integer = Stream.Read(Buffer, Read, Length - Read)
                        If Got <= 0 Then Exit While
                        Read += Got
                    End While
                    Result.LatencyMs = GetTimeMs() - Started
                    Using Body As New MemoryStream(Buffer, 0, Read)
                        ReadVarIntFromStream(Body) 'packet id
                        Dim Json As String = ReadStringFromStream(Body)
                        Dim Root As JObject = JObject.Parse(Json)
                        Result.VersionName = If(Root("version") Is Nothing OrElse Root("version")("name") Is Nothing, "", Root("version")("name").ToString())
                        If Root("players") IsNot Nothing Then
                            If Root("players")("online") IsNot Nothing Then Integer.TryParse(Root("players")("online").ToString(), Result.PlayersOnline)
                            If Root("players")("max") IsNot Nothing Then Integer.TryParse(Root("players")("max").ToString(), Result.PlayersMax)
                        End If
                        Result.Motd = ParseMotd(Root("description"))
                        Result.Success = True
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Result.ErrorText = ex.Message
            Result.Success = False
        End Try
        Return Result
    End Function

    ''' <summary>
    ''' 兼容字符串与 {text, extra} 两种 MOTD 写法。
    ''' </summary>
    Private Function ParseMotd(Token As JToken) As String
        If Token Is Nothing Then Return ""
        Try
            If Token.Type = JTokenType.String Then Return StripColors(Token.ToString())
            Dim Obj = TryCast(Token, JObject)
            If Obj Is Nothing Then Return Token.ToString()
            Dim Builder As New StringBuilder
            If Obj("text") IsNot Nothing Then Builder.Append(Obj("text").ToString())
            Dim Extra = TryCast(Obj("extra"), JArray)
            If Extra IsNot Nothing Then
                For Each Part In Extra
                    If Part.Type = JTokenType.String Then
                        Builder.Append(Part.ToString())
                    ElseIf Part.Type = JTokenType.Object Then
                        If Part("text") IsNot Nothing Then Builder.Append(Part("text").ToString())
                    End If
                Next
            End If
            Return StripColors(Builder.ToString())
        Catch ex As Exception
            Return ""
        End Try
    End Function

    ''' <summary>
    ''' 去掉 MOTD 里的 § 颜色与格式代码。
    ''' </summary>
    Private Function StripColors(Text As String) As String
        If String.IsNullOrEmpty(Text) Then Return ""
        Dim Builder As New StringBuilder(Text.Length)
        Dim Skip As Boolean = False
        For Each Ch In Text
            If Skip Then
                Skip = False
            ElseIf Ch = "§"c Then
                Skip = True
            Else
                Builder.Append(Ch)
            End If
        Next
        Return Builder.ToString()
    End Function

    Private Sub WriteVarInt(Stream As Stream, Value As Long)
        Dim Data As Byte() = EncodeVarInt(Value)
        Stream.Write(Data, 0, Data.Length)
    End Sub

    Private Function EncodeVarInt(Value As Long) As Byte()
        Dim Result As New List(Of Byte)
        Dim Unsigned As Long = Value And &HFFFFFFFFL
        Do
            Dim Temp As Byte = CByte(Unsigned And &H7F)
            Unsigned = Unsigned >> 7
            If Unsigned <> 0 Then Temp = Temp Or &H80
            Result.Add(Temp)
        Loop While Unsigned <> 0
        Return Result.ToArray()
    End Function

    Private Sub WriteString(Stream As Stream, Text As String)
        Dim Data As Byte() = Encoding.UTF8.GetBytes(Text)
        WriteVarInt(Stream, Data.Length)
        Stream.Write(Data, 0, Data.Length)
    End Sub

    Private Sub WritePacket(Stream As Stream, Payload As Byte())
        Dim Header As Byte() = EncodeVarInt(Payload.Length)
        Stream.Write(Header, 0, Header.Length)
        Stream.Write(Payload, 0, Payload.Length)
        Stream.Flush()
    End Sub

    Private Function ReadVarInt(Stream As Stream) As Integer
        Dim Value As Integer = 0
        Dim Shift As Integer = 0
        Do
            Dim NextByte As Integer = Stream.ReadByte()
            If NextByte < 0 Then Throw New EndOfStreamException("连接已关闭")
            Value = Value Or ((NextByte And &H7F) << Shift)
            If (NextByte And &H80) = 0 Then Return Value
            Shift += 7
            If Shift > 35 Then Throw New InvalidDataException("VarInt 过长")
        Loop
    End Function

    Private Function ReadVarIntFromStream(Stream As Stream) As Integer
        Return ReadVarInt(Stream)
    End Function

    Private Function ReadStringFromStream(Stream As Stream) As String
        Dim Length As Integer = ReadVarInt(Stream)
        If Length <= 0 Then Return ""
        Dim Buffer(Length - 1) As Byte
        Dim Read As Integer = 0
        While Read < Length
            Dim Got As Integer = Stream.Read(Buffer, Read, Length - Read)
            If Got <= 0 Then Exit While
            Read += Got
        End While
        Return Encoding.UTF8.GetString(Buffer, 0, Read)
    End Function

End Module
