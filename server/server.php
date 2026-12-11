<?php
declare(strict_types=1);

header('Content-Type: application/json; charset=utf-8');
header('Cache-Control: no-store');

require_once __DIR__ . '/rcon.php';

define('PCL_SERVER_TOKEN', getenv('PCL_SERVER_TOKEN') ?: 'change-me');
const TOKEN = PCL_SERVER_TOKEN;
const UNIT = 'mc-26.3-fabric';
const ADDRESS = '189.105.65.219:25565';
const CTL_DIR = '/www/pcl-server-ctl';
const SERVER_DIR = '/opt/mc-26.3-fabric';
const RCON_PORT = 25575;
const MAX_TEXT = 262144;

function respond(array $data, int $code = 200): void
{
    http_response_code($code);
    echo json_encode($data, JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES);
    exit;
}

function read_state(): array
{
    $file = CTL_DIR . '/state.json';
    if (!is_file($file)) {
        return [];
    }
    $data = json_decode((string)@file_get_contents($file), true);
    return is_array($data) ? $data : [];
}

function rcon_password(): string
{
    static $cached = null;
    if ($cached !== null) {
        return $cached;
    }
    $cached = '';
    $props = @file_get_contents(SERVER_DIR . '/server.properties');
    if ($props !== false && preg_match('/^rcon\.password=(.*)$/m', $props, $m)) {
        $cached = trim($m[1]);
    }
    return $cached;
}

function rcon(): ?Rcon
{
    $password = rcon_password();
    if ($password === '') {
        return null;
    }
    $client = new Rcon('127.0.0.1', RCON_PORT, $password);
    return $client->connect() ? $client : null;
}

function safe_path(string $relative): ?string
{
    $relative = str_replace('\\', '/', $relative);
    $relative = ltrim($relative, '/');
    if ($relative === '' || str_contains($relative, '..')) {
        return null;
    }
    $full = realpath(SERVER_DIR . '/' . $relative);
    if ($full === false || !str_starts_with($full, SERVER_DIR . '/')) {
        return null;
    }
    return $full;
}

function is_text_file(string $path): bool
{
    $ext = strtolower(pathinfo($path, PATHINFO_EXTENSION));
    return in_array($ext, ['properties', 'json', 'txt', 'toml', 'yaml', 'yml', 'cfg', 'conf', 'log', 'sh', 'md', 'zen'], true);
}

$token = isset($_GET['token']) ? (string)$_GET['token'] : '';
if (!hash_equals(TOKEN, $token)) {
    respond(['ok' => false, 'msg' => '令牌不正确'], 403);
}

$action = isset($_GET['action']) ? (string)$_GET['action'] : 'status';
$state = read_state();
$stateText = (string)($state['state'] ?? 'unknown');
$running = $stateText === 'active';

switch ($action) {
    case 'status':
        respond([
            'ok' => true,
            'running' => $running,
            'state' => $stateText,
            'address' => ADDRESS,
            'msg' => $running ? '服务器正在运行' : '服务器未运行',
        ]);
        break;

    case 'info':
        $players = null;
        $max = null;
        $version = '';
        $client = rcon();
        if ($client) {
            $list = $client->command('list');
            $client->close();
            if ($list !== null && preg_match('/There are (\d+) of a max of (\d+) players online:?\s*(.*)$/i', $list, $m)) {
                $players = (int)$m[1];
                $max = (int)$m[2];
                $names = trim($m[3]);
                $version = '';
            }
        }
        respond([
            'ok' => true,
            'running' => $running,
            'state' => $stateText,
            'address' => ADDRESS,
            'players' => $players,
            'max' => $max,
            'version' => $version,
            'rcon' => rcon_password() !== '',
        ]);
        break;

    case 'players':
        $client = rcon();
        if (!$client) {
            respond(['ok' => false, 'msg' => '无法连接 RCON，请确认服务器已启动且开启 rcon'], 503);
        }
        $list = $client->command('list');
        $client->close();
        if ($list === null) {
            respond(['ok' => false, 'msg' => 'RCON 没有返回内容'], 502);
        }
        $names = [];
        $online = 0;
        $max = 0;
        if (preg_match('/There are (\d+) of a max of (\d+) players online:?\s*(.*)$/i', $list, $m)) {
            $online = (int)$m[1];
            $max = (int)$m[2];
            $text = trim($m[3]);
            if ($text !== '') {
                $names = array_values(array_filter(array_map('trim', explode(',', $text))));
            }
        }
        $ops = [];
        $opsFile = SERVER_DIR . '/ops.json';
        if (is_file($opsFile)) {
            $decoded = json_decode((string)file_get_contents($opsFile), true);
            if (is_array($decoded)) {
                foreach ($decoded as $entry) {
                    if (isset($entry['name'])) {
                        $ops[] = (string)$entry['name'];
                    }
                }
            }
        }
        respond(['ok' => true, 'online' => $online, 'max' => $max, 'players' => $names, 'ops' => $ops]);
        break;

    case 'cmd':
        $command = isset($_GET['c']) ? trim((string)$_GET['c']) : '';
        $target = isset($_GET['p']) ? trim((string)$_GET['p']) : '';
        $allow = ['kick', 'op', 'deop', 'ban', 'pardon', 'whitelist', 'gamemode', 'tp', 'say', 'save-all', 'stop'];
        if (!in_array($command, $allow, true)) {
            respond(['ok' => false, 'msg' => '不支持的命令'], 400);
        }
        if ($command === 'save-all' || $command === 'stop') {
            $line = $command;
        } else {
            if ($target === '' || !preg_match('/^[A-Za-z0-9_]{1,16}$/', $target)) {
                respond(['ok' => false, 'msg' => '玩家名不合法'], 400);
            }
            $line = $command . ' ' . $target;
        }
        $client = rcon();
        if (!$client) {
            respond(['ok' => false, 'msg' => '无法连接 RCON'], 503);
        }
        $result = $client->command($line);
        $client->close();
        respond(['ok' => true, 'result' => $result ?? '']);
        break;

    case 'files':
        $dir = isset($_GET['path']) ? (string)$_GET['path'] : '';
        $full = $dir === '' ? realpath(SERVER_DIR) : safe_path($dir);
        if ($full === false || $full === null || !is_dir($full)) {
            respond(['ok' => false, 'msg' => '目录不存在'], 404);
        }
        $items = [];
        foreach (scandir($full) ?: [] as $name) {
            if ($name === '.' || $name === '..') {
                continue;
            }
            $path = $full . '/' . $name;
            $items[] = [
                'name' => $name,
                'dir' => is_dir($path),
                'size' => is_dir($path) ? 0 : (int)@filesize($path),
                'mtime' => (int)@filemtime($path),
                'editable' => !is_dir($path) && is_text_file($path) && (int)@filesize($path) <= MAX_TEXT,
            ];
        }
        usort($items, static fn(array $a, array $b): int => ($b['dir'] <=> $a['dir']) ?: strcmp($a['name'], $b['name']));
        respond(['ok' => true, 'path' => $dir, 'items' => $items]);
        break;

    case 'file':
        $target = isset($_GET['path']) ? (string)$_GET['path'] : '';
        $full = safe_path($target);
        if ($full === null || !is_file($full)) {
            respond(['ok' => false, 'msg' => '文件不存在'], 404);
        }
        if (!is_text_file($full)) {
            respond(['ok' => false, 'msg' => '这个文件不是可编辑的文本文件'], 400);
        }
        if ((int)filesize($full) > MAX_TEXT) {
            respond(['ok' => false, 'msg' => '文件过大，超过 256 KB'], 400);
        }
        respond(['ok' => true, 'path' => $target, 'content' => (string)file_get_contents($full)]);
        break;

    case 'writefile':
        $target = isset($_GET['path']) ? (string)$_GET['path'] : '';
        $full = safe_path($target);
        if ($full === null) {
            respond(['ok' => false, 'msg' => '路径不合法'], 400);
        }
        if (!is_text_file($full)) {
            respond(['ok' => false, 'msg' => '只能修改文本配置文件'], 400);
        }
        $content = file_get_contents('php://input');
        if ($content === false) {
            $content = '';
        }
        if (strlen($content) > MAX_TEXT) {
            respond(['ok' => false, 'msg' => '内容超过 256 KB'], 400);
        }
        if (!is_writable(dirname($full))) {
            respond(['ok' => false, 'msg' => '目录不可写'], 500);
        }
        $backup = $full . '.bak-' . date('YmdHis');
        if (is_file($full)) {
            @copy($full, $backup);
        }
        $written = @file_put_contents($full, $content);
        if ($written === false) {
            respond(['ok' => false, 'msg' => '写入失败'], 500);
        }
        respond(['ok' => true, 'path' => $target, 'bytes' => $written, 'backup' => is_file($backup) ? basename($backup) : '']);
        break;

    case 'start':
    case 'restart':
    case 'stop':
        if ($action === 'start' && $running) {
            respond(['ok' => true, 'running' => true, 'state' => $stateText, 'address' => ADDRESS, 'msg' => '服务器已经在运行']);
        }
        if ($action === 'stop' && !$running) {
            respond(['ok' => true, 'running' => false, 'state' => $stateText, 'address' => ADDRESS, 'msg' => '服务器本来就没有运行']);
        }
        $nonce = bin2hex(random_bytes(6));
        $tmp = CTL_DIR . '/cmd.tmp';
        if (@file_put_contents($tmp, $action . "\n" . $nonce . "\n") === false || !@rename($tmp, CTL_DIR . '/cmd')) {
            respond(['ok' => false, 'msg' => '写入控制指令失败'], 500);
        }
        $deadline = time() + 40;
        while (time() < $deadline) {
            usleep(500000);
            $state = read_state();
            if (($state['nonce'] ?? '') === $nonce) {
                $stateText = (string)($state['state'] ?? 'unknown');
                $running = $stateText === 'active';
                $ok = $action === 'stop' ? !$running : $running;
                respond([
                    'ok' => $ok,
                    'running' => $running,
                    'state' => $stateText,
                    'address' => ADDRESS,
                    'msg' => $ok ? ($action === 'stop' ? '服务器已停止' : '服务器已启动') : ('操作未完成，当前状态：' . $stateText),
                ]);
            }
        }
        respond(['ok' => false, 'msg' => '等待服务器响应超时'], 504);
        break;

    default:
        respond(['ok' => false, 'msg' => '未知操作'], 400);
}
