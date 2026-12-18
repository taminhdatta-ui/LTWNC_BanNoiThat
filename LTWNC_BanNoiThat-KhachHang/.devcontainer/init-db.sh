#!/usr/bin/env bash
set -euo pipefail

SQLCMD="/opt/mssql-tools18/bin/sqlcmd"
HOST="db"
USER="sa"
PASS="${MSSQL_SA_PASSWORD:-Furniturio@2026!}"
SQL_DIR="/repo/Webisite_BánNộiThất/File prompt/Query"

echo "Checking if QuanLyNoiThatDB schema already exists..."
EXISTS=$("$SQLCMD" -S "$HOST" -U "$USER" -P "$PASS" -C -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID(N'QuanLyNoiThatDB.dbo.SanPham', N'U') IS NULL THEN 0 ELSE 1 END;" | tr -d '[:space:]')

if [ "$EXISTS" = "1" ]; then
  echo "QuanLyNoiThatDB is already initialized."
  exit 0
fi

echo "Initializing QuanLyNoiThatDB from $SQL_DIR..."
for f in \
  "01_tao_co_so_du_lieu.sql" \
  "02_tao_bang.sql" \
  "03_rang_buoc_unique_check.sql" \
  "04_khoa_ngoai.sql" \
  "05_tao_index.sql" \
  "06_du_lieu_mau.sql" \
  "07_tao_view.sql" \
  "08_procedure_trigger.sql"; do
  echo "Running $f..."
  "$SQLCMD" -S "$HOST" -U "$USER" -P "$PASS" -C -b -f 65001 -i "$SQL_DIR/$f"
done

echo "QuanLyNoiThatDB initialized successfully."
