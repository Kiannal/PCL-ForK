<?php
declare(strict_types=1);

/**
 * 资源文件中转（安全版）
 *  - 已缓存：整文件请求走 nginx X-Accel 直发；分段请求由 PHP 从缓存切片返回 206
 *  - 未缓存：直接 302 到原始下载地址，保证不会比直连更慢
 *  - 预热脚本可以把常用文件提前拉进缓存
 */

const CACHE_DIR = '/www/wwwroot/pcl-update/mfilecache';
const URL_PREFIX = '/_mfilecache';
const ALLOW_HOSTS = [
    'cdn.modrinth.com',
    'edge.forgecdn.net',
    'mediafilez.forgecdn.net',
    'media.forgecdn.net',
    'github.com',
    'objects.githubusercontent.com',
];

$raw = isset($_GET['u']) ? (string)$_GET['u'] : '';
$target = $raw;
for ($i = 0; $i < 4 && !preg_match('#^https?://#i', $target); $i++) {
    $target = rawurldecode($target);
}
if (!preg_match('#^https?://#i', $target)) {
    http_response_code(400);
    echo 'bad url';
    exit;
}
$host = strtolower((string)parse_url($target, PHP_URL_HOST));
if (!in_array($host, ALLOW_HOSTS, true)) {
    http_response_code(403);
    echo 'host not allowed';
    exit;
}

$rangeHeader = isset($_SERVER['HTTP_RANGE']) ? (string)$_SERVER['HTTP_RANGE'] : '';
// 兼容不同客户端对 URL 的编码层级：按原样与再解码各算一次缓存键
$key = sha1($target);
$rel = substr($key, 0, 2) . '/' . $key . '.bin';
$file = CACHE_DIR . '/' . $rel;
if (!is_file($file)) {
    $aliasTarget = rawurldecode($target);
    $aliasKey = sha1($aliasTarget);
    $aliasRel = substr($aliasKey, 0, 2) . '/' . $aliasKey . '.bin';
    $aliasFile = CACHE_DIR . '/' . $aliasRel;
    if (is_file($aliasFile)) {
        $rel = $aliasRel;
        $file = $aliasFile;
    }
}

if (!is_file($file) || filesize($file) === 0) {
    header('Location: ' . $target, true, 302);
    header('X-Cache: PASSTHROUGH');
    exit;
}

@touch($file);
$size = (int)filesize($file);

if ($rangeHeader === '') {
    header('X-Accel-Redirect: ' . URL_PREFIX . '/' . $rel);
    header('X-Cache: HIT');
    header('Content-Type: application/octet-stream');
    header('Accept-Ranges: bytes');
    header('Content-Length: ' . $size);
    exit;
}

$start = 0;
$end = $size - 1;
if (preg_match('/bytes=(\d*)-(\d*)/', $rangeHeader, $m)) {
    if ($m[1] !== '') {
        $start = (int)$m[1];
    }
    if ($m[2] !== '') {
        $end = min((int)$m[2], $size - 1);
    }
}
if ($start > $end || $start >= $size) {
    http_response_code(416);
    header('Content-Range: bytes */' . $size);
    exit;
}

$length = $end - $start + 1;
http_response_code(206);
header('Content-Type: application/octet-stream');
header('Accept-Ranges: bytes');
header('X-Cache: HIT');
header('Content-Range: bytes ' . $start . '-' . $end . '/' . $size);
header('Content-Length: ' . $length);

$fp = @fopen($file, 'rb');
if ($fp === false) {
    exit;
}
fseek($fp, $start);
$left = $length;
while ($left > 0 && !feof($fp)) {
    $chunk = fread($fp, (int)min(262144, $left));
    if ($chunk === false || $chunk === '') {
        break;
    }
    echo $chunk;
    $left -= strlen($chunk);
}
fclose($fp);
