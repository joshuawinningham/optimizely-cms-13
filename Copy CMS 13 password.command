#!/bin/bash
set -eu
cd "$(dirname "$0")"
if [[ ! -s .local/editor-password ]]; then echo 'Start CMS 13 first.'; exit 1; fi
pbcopy < .local/editor-password
echo 'Initial password copied for editor13. Paste it only at http://localhost:5088/Util/Login.'
echo 'This password will clear from the clipboard in 45 seconds if it is still there.'
sleep 45
if pbpaste | cmp -s - .local/editor-password; then pbcopy < /dev/null; fi
