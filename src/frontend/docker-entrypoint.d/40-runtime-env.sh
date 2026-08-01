#!/bin/sh
set -eu

INDEX_FILE="/usr/share/nginx/html/index.html"
API_URL="${VITE_API_URL:-}"
ESCAPED_API_URL=$(printf '%s' "$API_URL" | sed 's/[\/&]/\\&/g')

if [ -f "$INDEX_FILE" ]; then
  sed -i "s|__VITE_API_URL__|$ESCAPED_API_URL|g" "$INDEX_FILE"
fi
