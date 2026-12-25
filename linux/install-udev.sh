#!/usr/bin/env bash
set -euo pipefail

echo "Memasang aturan udev untuk /dev/uinput agar MainPad bisa berjalan tanpa sudo..."
sudo modprobe uinput || true
echo 'KERNEL=="uinput", MODE="0660", GROUP="input", OPTIONS+="static_node=uinput"' | sudo tee /etc/udev/rules.d/99-mainpad.rules >/dev/null
sudo usermod -aG input "$USER"
sudo udevadm control --reload-rules
sudo udevadm trigger /dev/uinput || true

echo "Selesai! Silakan logout/login ulang agar grup 'input' aktif, lalu jalankan ./mainpad-linux"
