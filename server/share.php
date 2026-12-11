<?php
declare(strict_types=1);

header('Content-Type: application/json; charset=utf-8');
header('Cache-Control: no-store');
header('Access-Control-Allow-Origin: *');
header('Access-Control-Allow-Headers: Content-Type');
header('Access-Control-Allow-Methods: GET, POST, OPTIONS');
if (($_SERVER['REQUEST_METHOD'] ?? '') === 'OPTIONS') {
    http_response_code(204);
    exit;
}

const SHARE_DIR = '/www/pcl-fork-shares';
const MAX_BODY = 1048576;
const MAX_ITEMS = 800;
const CODE_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
const CODE_LENGTH = 8;

function fail(string $msg, int $status = 400): void
{
    http_response_code($status);
    echo json_encode(['ok' => false, 'msg' => $msg], JSON_UNESCAPED_UNICODE);
    exit;
}

function ensureDir(): void
{
    if (!is_dir(SHARE_DIR)) {
        if (!mkdir(SHARE_DIR, 0750, true) && !is_dir(SHARE_DIR)) {
            fail('分享目录不可用', 500);
        }
    }
}

function newCode(): string
{
    $max = strlen(CODE_ALPHABET) - 1;
    for ($attempt = 0; $attempt < 20; $attempt++) {
        $code = '';
        for ($i = 0; $i < CODE_LENGTH; $i++) {
            $code .= CODE_ALPHABET[random_int(0, $max)];
        }
        if (!file_exists(SHARE_DIR . '/' . $code . '.json')) {
            return $code;
        }
    }
    fail('生成邀请码失败，请稍后再试', 500);
}

function cleanFiles($list): array
{
    if (!is_array($list)) {
        return [];
    }
    $out = [];
    foreach (array_slice($list, 0, MAX_ITEMS) as $item) {
        if (!is_array($item)) {
            continue;
        }
        $name = isset($item['file']) && is_string($item['file']) ? basename($item['file']) : '';
        if ($name === '' || strlen($name) > 200) {
            continue;
        }
        $url = isset($item['url']) && is_string($item['url']) ? $item['url'] : '';
        if ($url !== '' && !preg_match('#^https?://#i', $url)) {
            $url = '';
        }
        $out[] = [
            'file' => $name,
            'sha1' => isset($item['sha1']) && is_string($item['sha1']) ? substr($item['sha1'], 0, 40) : '',
            'url' => $url,
            'size' => isset($item['size']) ? max(0, (int)$item['size']) : 0,
        ];
    }
    return $out;
}

function actionCreate(): void
{
    ensureDir();
    $raw = file_get_contents('php://input', false, null, 0, MAX_BODY + 1);
    if ($raw === false || $raw === '') {
        fail('请求内容为空');
    }
    if (strlen($raw) > MAX_BODY) {
        fail('分享内容过大，请减少 Mod 数量', 413);
    }
    $body = json_decode($raw, true);
    if (!is_array($body) || !isset($body['pack']) || !is_array($body['pack'])) {
        fail('请求格式不正确');
    }
    $pack = $body['pack'];
    $name = isset($pack['name']) && is_string($pack['name']) ? trim($pack['name']) : '';
    if ($name === '') {
        $name = '未命名实例';
    }
    $name = mb_substr($name, 0, 120, 'UTF-8');

    $expireDays = isset($pack['expireDays']) ? (int)$pack['expireDays'] : 7;
    if ($expireDays < 0) {
        $expireDays = 0;
    }
    if ($expireDays > 3650) {
        $expireDays = 3650;
    }
    $writable = !empty($pack['writable']);
    $mods = cleanFiles($pack['mods'] ?? []);
    $packs = cleanFiles($pack['resourcepacks'] ?? []);
    $shaders = cleanFiles($pack['shaderpacks'] ?? []);
    if (count($mods) + count($packs) + count($shaders) === 0) {
        fail('这个实例没有可分享的 Mod、资源包或光影包');
    }

    $now = time();
    $record = [
        'created' => gmdate('c', $now),
        'expireAt' => $expireDays === 0 ? '' : gmdate('c', $now + $expireDays * 86400),
        'writable' => $writable,
        'pack' => [
            'name' => $name,
            'minecraft' => isset($pack['minecraft']) && is_string($pack['minecraft']) ? substr($pack['minecraft'], 0, 40) : '',
            'loader' => isset($pack['loader']) && is_string($pack['loader']) ? substr($pack['loader'], 0, 60) : '',
            'loaderVersion' => isset($pack['loaderVersion']) && is_string($pack['loaderVersion']) ? substr($pack['loaderVersion'], 0, 60) : '',
            'created' => isset($pack['created']) && is_string($pack['created']) ? substr($pack['created'], 0, 40) : gmdate('c', $now),
            'mods' => $mods,
            'resourcepacks' => $packs,
            'shaderpacks' => $shaders,
        ],
    ];

    $code = newCode();
    $target = SHARE_DIR . '/' . $code . '.json';
    $tmp = $target . '.tmp';
    if (file_put_contents($tmp, json_encode($record, JSON_UNESCAPED_UNICODE)) === false) {
        fail('保存分享失败', 500);
    }
    if (!rename($tmp, $target)) {
        @unlink($tmp);
        fail('保存分享失败', 500);
    }
    @chmod($target, 0640);

    echo json_encode([
        'ok' => true,
        'code' => $code,
        'url' => 'https://pcl-fork.xin/share.html?c=' . $code,
        'expireAt' => $record['expireAt'],
        'msg' => '分享已创建',
    ], JSON_UNESCAPED_UNICODE);
}

function actionGet(): void
{
    $code = isset($_GET['code']) ? strtoupper(trim((string)$_GET['code'])) : '';
    if (!preg_match('/^[' . CODE_ALPHABET . ']{4,12}$/', $code)) {
        fail('邀请码格式不正确');
    }
    $path = SHARE_DIR . '/' . $code . '.json';
    if (!is_file($path)) {
        fail('邀请码不存在或已被清理', 404);
    }
    $raw = file_get_contents($path);
    $record = json_decode((string)$raw, true);
    if (!is_array($record) || !isset($record['pack'])) {
        fail('分享数据已损坏', 500);
    }
    $expireAt = isset($record['expireAt']) ? (string)$record['expireAt'] : '';
    if ($expireAt !== '' && strtotime($expireAt) !== false && strtotime($expireAt) < time()) {
        @unlink($path);
        fail('邀请码已过期', 410);
    }
    echo json_encode([
        'ok' => true,
        'writable' => !empty($record['writable']),
        'expireAt' => $expireAt,
        'pack' => $record['pack'],
    ], JSON_UNESCAPED_UNICODE);
}

$action = isset($_GET['action']) ? (string)$_GET['action'] : '';
if ($action === 'create') {
    if (($_SERVER['REQUEST_METHOD'] ?? 'GET') !== 'POST') {
        fail('创建分享必须使用 POST', 405);
    }
    actionCreate();
} elseif ($action === 'get') {
    actionGet();
} else {
    fail('未知的操作', 404);
}
