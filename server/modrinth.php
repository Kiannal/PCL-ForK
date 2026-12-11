<?php
declare(strict_types=1);

/**
 * Modrinth API 中转：
 *  - 磁盘缓存（按路径分类 TTL，命中直接返回）
 *  - gzip 压缩
 *  - 上游 HTTP/2 + keepalive
 *  - _p 里自带的查询串会统一解析并重新编码后再发给上游
 */

const CACHE_DIR = '/www/wwwroot/pcl-update/mrcache';
const UPSTREAM = 'https://api.modrinth.com';
const UA = 'PCL-ForK/2.99 (relay)';

$path = isset($_GET['_p']) ? (string)$_GET['_p'] : '/v2/search';
$query = $_GET;
unset($query['_p']);

$pathOnly = $path;
$pathQuery = '';
if (str_contains($path, '?')) {
    [$pathOnly, $pathQuery] = explode('?', $path, 2);
}
$merged = $query;
if ($pathQuery !== '') {
    parse_str($pathQuery, $extra);
    if (is_array($extra)) {
        $merged = array_merge($extra, $query);
    }
}
ksort($merged);

$ttl = 60;
if (str_contains($pathOnly, '/v2/search')) {
    $ttl = 120;
} elseif (preg_match('#/v2/project/[^/]+/version#', $pathOnly)) {
    $ttl = 300;
} elseif (preg_match('#/v2/project/[^/]+$#', $pathOnly)) {
    $ttl = 600;
} elseif (str_contains($pathOnly, '/v2/tag/')) {
    $ttl = 3600;
}

$cacheKey = md5($pathOnly . '?' . http_build_query($merged));
$cacheFile = CACHE_DIR . '/' . substr($cacheKey, 0, 2) . '/' . $cacheKey . '.json';
$acceptGzip = isset($_SERVER['HTTP_ACCEPT_ENCODING']) && stripos((string)$_SERVER['HTTP_ACCEPT_ENCODING'], 'gzip') !== false;

function respond(int $code, string $body, string $ctype, bool $gzip, string $cacheState): void
{
    http_response_code($code);
    header('Content-Type: ' . $ctype);
    header('Access-Control-Allow-Origin: *');
    header('X-Cache: ' . $cacheState);
    header('Cache-Control: public, max-age=30');
    if ($gzip) {
        header('Content-Encoding: gzip');
        $body = gzencode($body, 6);
    }
    header('Content-Length: ' . strlen($body));
    echo $body;
    exit;
}

if (is_file($cacheFile) && (time() - (int)filemtime($cacheFile)) < $ttl) {
    $cached = @file_get_contents($cacheFile);
    if ($cached !== false && $cached !== '') {
        respond(200, $cached, 'application/json; charset=utf-8', $acceptGzip, 'HIT');
    }
}

$url = UPSTREAM . $pathOnly . ($merged ? '?' . http_build_query($merged) : '');
$ch = curl_init($url);
curl_setopt_array($ch, [
    CURLOPT_RETURNTRANSFER => true,
    CURLOPT_FOLLOWLOCATION => true,
    CURLOPT_TIMEOUT => 20,
    CURLOPT_CONNECTTIMEOUT => 6,
    CURLOPT_ENCODING => 'gzip',
    CURLOPT_HTTP_VERSION => CURL_HTTP_VERSION_2_0,
    CURLOPT_TCP_KEEPALIVE => 1,
    CURLOPT_SSL_VERIFYPEER => true,
    CURLOPT_HTTPHEADER => [
        'User-Agent: ' . UA,
        'Accept: application/json',
    ],
]);
$body = curl_exec($ch);
$code = (int)curl_getinfo($ch, CURLINFO_HTTP_CODE);
$ctype = (string)curl_getinfo($ch, CURLINFO_CONTENT_TYPE);
curl_close($ch);

if ($body === false || $code >= 500 || $code === 0) {
    if (is_file($cacheFile)) {
        $stale = @file_get_contents($cacheFile);
        if ($stale !== false && $stale !== '') {
            respond(200, $stale, 'application/json; charset=utf-8', $acceptGzip, 'STALE');
        }
    }
    respond(502, '{"error":"upstream unavailable"}', 'application/json; charset=utf-8', $acceptGzip, 'MISS');
}

if ($code === 200 && strlen($body) < 4 * 1024 * 1024) {
    $dir = dirname($cacheFile);
    if (!is_dir($dir)) {
        @mkdir($dir, 0775, true);
    }
    $tmp = $cacheFile . '.' . getmypid() . '.tmp';
    if (@file_put_contents($tmp, $body) !== false) {
        @rename($tmp, $cacheFile);
    }
}

respond($code ?: 502, $body, $ctype ?: 'application/json; charset=utf-8', $acceptGzip, 'MISS');
