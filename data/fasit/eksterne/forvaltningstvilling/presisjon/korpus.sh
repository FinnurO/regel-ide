#!/bin/sh
# Leser korpuset i den delte basen regelide, bare SELECT i en skrivebeskyttet transaksjon. Bruk: sh korpus.sh "select ..."
# Skriver aldri, og rører ingen annen base. Utdata: én rad per linje, kolonner skilt med |.
printf "set default_transaction_read_only=on; begin read only; %s; commit;\n" "$1" \
  | MSYS_NO_PATHCONV=1 podman exec -i regel-ide-postgres-1 psql -U postgres -d regelide -At -F '|' -v ON_ERROR_STOP=1 \
  | grep -vE '^(SET|BEGIN|COMMIT)$'
