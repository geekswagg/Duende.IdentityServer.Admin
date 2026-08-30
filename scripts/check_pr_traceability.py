#!/usr/bin/env python3
"""
check_pr_traceability.py — CI traceability gate (CMMI) for Centauri Identity.

Fails a pull-request build unless the PR links at least one **Requirement**
(CMMI's user story). Run only on PR builds. Uses the pipeline's
System.AccessToken (enable "Allow scripts to access the OAuth token" / map
SYSTEM_ACCESSTOKEN env) — no PAT needed in CI.

Reads from the standard pipeline env:
  SYSTEM_COLLECTIONURI, SYSTEM_TEAMPROJECT, BUILD_REPOSITORY_ID,
  SYSTEM_PULLREQUEST_PULLREQUESTID, SYSTEM_ACCESSTOKEN
Exit 0 = pass, 1 = gate fail, 0 = skipped (not a PR build).
"""
import os, sys, json, base64, urllib.request

# Pipeline agents on Windows default to cp1252; keep the report readable.
for _s in (sys.stdout, sys.stderr):
    try:
        _s.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass

REQUIRED_TYPES = {"Requirement"}  # the CMMI story level

def _get(url, token):
    auth = base64.b64encode(f":{token}".encode()).decode()
    req = urllib.request.Request(url, headers={"Authorization": f"Basic {auth}",
                                               "Accept": "application/json"})
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode())

def main():
    pr = os.environ.get("SYSTEM_PULLREQUEST_PULLREQUESTID")
    if not pr:
        print("Not a PR build — traceability gate skipped."); return 0
    col = os.environ["SYSTEM_COLLECTIONURI"].rstrip("/")
    proj = os.environ["SYSTEM_TEAMPROJECT"]
    repo = os.environ["BUILD_REPOSITORY_ID"]
    token = os.environ["SYSTEM_ACCESSTOKEN"]
    base = f"{col}/{proj}/_apis/git/repositories/{repo}"
    refs = _get(f"{base}/pullRequests/{pr}/workitems?api-version=7.0", token).get("value", [])
    if not refs:
        print("::error::Traceability gate FAILED — this PR links no work items. "
              "Link a Requirement (Resolves #<id>) before merging.")
        return 1
    ids = [w["id"] for w in refs]
    detail = _get(f"{col}/{proj}/_apis/wit/workitems?ids={','.join(ids)}&fields=System.WorkItemType,System.Title&api-version=7.0", token)
    types = [(w["id"], w["fields"]["System.WorkItemType"], w["fields"].get("System.Title", "")) for w in detail.get("value", [])]
    has_req = any(t in REQUIRED_TYPES for _, t, _ in types)
    print("Linked work items:")
    for wid, t, title in types:
        print(f"  #{wid} [{t}] {title[:60]}")
    if not has_req:
        print(f"::error::Traceability gate FAILED — PR links work items but none is a "
              f"{'/'.join(REQUIRED_TYPES)}. Link the user story (Requirement).")
        return 1
    print("Traceability gate PASSED — a Requirement is linked.")
    return 0

if __name__ == "__main__":
    sys.exit(main())
