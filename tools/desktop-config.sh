set -eu
base=/home/ubuntu/civilization-reset-test
test -f "$base/desktop_accounts.py"
sudo install -d /etc/systemd/system/civilization-reset-test.service.d
target=/etc/systemd/system/civilization-reset-test.service.d/desktop.conf
backup=/etc/systemd/system/civilization-reset-test.service.d/desktop-before-$(date +%s)
if sudo test -f "$target"; then sudo cp "$target" "$backup"; fi
restore() {
    if sudo test -f "$backup"; then sudo cp "$backup" "$target"; else sudo rm -f "$target"; fi
    sudo systemctl daemon-reload
    sudo systemctl restart civilization-reset-test
}
trap restore EXIT
sudo tee /etc/systemd/system/civilization-reset-test.service.d/desktop.conf >/dev/null <<'EOF'
[Service]
Environment=CR_DESKTOP_ACCOUNTS_DB=/var/lib/civilization-reset-test/desktop-accounts.sqlite
Environment=CR_DESKTOP_OPEN_REGISTRATION=1
UMask=0077
EOF
sudo systemctl daemon-reload
sudo systemctl restart civilization-reset-test
for attempt in 1 2 3 4 5; do
    if curl --fail --silent --max-time 2 http://127.0.0.1:8787/health >/dev/null; then trap - EXIT; exit 0; fi
    sleep 1
done
exit 1
