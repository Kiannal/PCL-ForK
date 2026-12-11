<?php
declare(strict_types=1);

/**
 * 最小 RCON 客户端（Source RCON 协议），只用于本机 127.0.0.1。
 */
final class Rcon
{
    private $socket = null;

    public function __construct(
        private string $host,
        private int $port,
        private string $password,
        private int $timeout = 3
    ) {
    }

    public function connect(): bool
    {
        $socket = @fsockopen($this->host, $this->port, $errno, $errstr, $this->timeout);
        if (!$socket) {
            return false;
        }
        stream_set_timeout($socket, $this->timeout);
        $this->socket = $socket;
        $this->send(3, $this->password);
        $response = $this->receive();
        if ($response === null || $response['id'] === -1) {
            $this->close();
            return false;
        }
        return true;
    }

    public function command(string $command): ?string
    {
        if ($this->socket === null) {
            return null;
        }
        $this->send(2, $command);
        $response = $this->receive();
        return $response['body'] ?? null;
    }

    public function close(): void
    {
        if ($this->socket !== null) {
            @fclose($this->socket);
            $this->socket = null;
        }
    }

    private function send(int $type, string $body): void
    {
        $payload = pack('V', 1) . pack('V', $type) . $body . "\x00\x00";
        fwrite($this->socket, pack('V', strlen($payload)) . $payload);
    }

    private function receive(): ?array
    {
        $sizeData = fread($this->socket, 4);
        if ($sizeData === false || strlen($sizeData) < 4) {
            return null;
        }
        $size = unpack('V', $sizeData)[1];
        if ($size < 10 || $size > 1024 * 1024) {
            return null;
        }
        $data = '';
        while (strlen($data) < $size) {
            $chunk = fread($this->socket, $size - strlen($data));
            if ($chunk === false || $chunk === '') {
                break;
            }
            $data .= $chunk;
        }
        if (strlen($data) < 10) {
            return null;
        }
        $id = unpack('V', substr($data, 0, 4))[1];
        $type = unpack('V', substr($data, 4, 4))[1];
        $body = substr($data, 8, $size - 10);
        return ['id' => $id, 'type' => $type, 'body' => $body];
    }
}
