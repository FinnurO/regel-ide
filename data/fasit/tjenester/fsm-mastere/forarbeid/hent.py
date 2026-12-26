import json, os, subprocess, sys, re, pathlib
# [ENDRET, fsg-generatoren 2026-12-26, docs/42 §3] Basen kan velges med REGELIDE_DB (for eksempel regelide_test); standard er den delte basen.
# Alltid en lesetransaksjon (bare SELECT).
DB = os.environ.get("REGELIDE_DB", "regelide")
def q(sql, db=None):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    wrapped = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", db or DB, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=wrapped.encode("utf-8"), capture_output=True, env=env)
    if r.returncode: raise RuntimeError(r.stderr.decode("utf-8", "replace"))
    lines = [l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")]
    return json.loads("\n".join(lines))
if __name__=="__main__":
    pat=sys.argv[1]
    rows=q(f"select tittel,kortnavn,eli,doctype,entitetsstatus,ikraft_status,length(akn_xml) n from rettskilder where (tittel ilike '{pat}' or kortnavn ilike '{pat}') and entitetsstatus='gjeldende' order by tittel limit 40")
    for r in rows: print(r)
