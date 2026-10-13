set -eu
# Private desktop endpoint; certificate key never leaves this server.
dir=/etc/caddy/desktop-tls
sudo install -d -m 700 "$dir"
if ! sudo test -f "$dir/server.crt"; then
    sudo openssl req -x509 -newkey rsa:2048 -sha256 -nodes -days 365 \
        -keyout "$dir/server.key" -out "$dir/server.crt" \
        -subj '/CN=193.112.177.60' -addext 'subjectAltName=IP:193.112.177.60' >/dev/null 2>&1
fi
sudo chown root:caddy "$dir" "$dir/server.key" "$dir/server.crt"
sudo chmod 750 "$dir"
sudo chmod 640 "$dir/server.key" "$dir/server.crt"
target=/etc/caddy/resources.d/civilization-reset-desktop.caddy
backup=/etc/caddy/desktop-before-$(date +%s)
mainbackup=${backup}.main
sudo cp /etc/caddy/Caddyfile "$mainbackup"
if sudo test -f "$target"; then sudo cp "$target" "$backup"; fi
restore() {
    sudo cp "$mainbackup" /etc/caddy/Caddyfile
    if sudo test -f "$backup"; then sudo cp "$backup" "$target"; else sudo rm -f "$target"; fi
    sudo systemctl restart caddy
}
trap restore EXIT
sudo tee "$target" >/dev/null <<'EOF'
https://193.112.177.60 {
    tls /etc/caddy/desktop-tls/server.crt /etc/caddy/desktop-tls/server.key
    @private path /dev/* /internal/* /admin/*
    handle @private {
        respond 404
    }
    @game path /v1/* /character/* /characters /tutorial/* /training/* /lobby/* /policies /health /room
    handle @game {
        request_body {
            max_size 1MB
        }
        reverse_proxy 127.0.0.1:8787
    }
    handle {
        respond 404
    }
}
EOF
if ! sudo grep -q 'default_sni 193.112.177.60' /etc/caddy/Caddyfile; then
    sudo sed -i '1i{\n    default_sni 193.112.177.60\n}' /etc/caddy/Caddyfile
fi
sudo caddy validate --config /etc/caddy/Caddyfile >/dev/null
sudo systemctl restart caddy
sudo curl --max-time 10 --fail --silent --cacert "$dir/server.crt" --resolve 193.112.177.60:443:127.0.0.1 https://193.112.177.60/health >/dev/null
trap - EXIT
sudo openssl x509 -in "$dir/server.crt" -outform DER | base64 -w0
printf '\n'
