#!/bin/sh
set -eu
config=/etc/nginx/olomove
rm -f /etc/nginx/conf.d/default.conf
mkdir -p /etc/nginx/snippets
cp "$config/olomove-limits.conf" /etc/nginx/conf.d/olomove-limits.conf
cp "$config/olomove-proxy.conf" /etc/nginx/snippets/olomove-proxy.conf
cp "$config/default-deny.conf" /etc/nginx/conf.d/default-deny.conf
if [ -s /etc/letsencrypt/live/olomove.michalsmajzr.cz/fullchain.pem ] \
    && [ -s /etc/letsencrypt/live/olomove.michalsmajzr.cz/privkey.pem ]; then
    cp "$config/olomove.conf" /etc/nginx/conf.d/olomove.conf
else
    cp "$config/olomove-http.conf" /etc/nginx/conf.d/olomove.conf
fi
nginx -t
exec nginx -g 'daemon off;'
