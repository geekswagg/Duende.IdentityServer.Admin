#!/usr/bin/env python3
"""
ado_trace.py — CMMI work-item <-> code traceability engine for Centauri Identity (ADO project 000).

Verbs:
  audit   [--area <path>] [--prs N]      Report traceability gaps (read-only).
  ensure  --feature <id> --req "<title>" [--task "<title>"] [--ac "<criteria>"]
                                          Find-or-create Requirement (+Task) under a Feature.
  link    --wi <id> (--pr repo:prId | --branch repo:branch | --commit repo:sha | --build id)
                                          Attach a vstfs artifact link to a work item.
  state   --wi <id> --to <State> [--reason "<r>"] [--comment "<c>"]
                                          Transition a work item's state.

Reads the ADO PAT from ~/.ado_pat. Always uses curl with UTF-8 decoding and the
json-patch content type for work-item writes. The canonical chain is
Epic -> Feature -> Requirement (the CMMI "user story", carries acceptance criteria)
-> Task; states are Proposed -> Active -> Resolved -> Closed.
"""
import sys, os, json, subprocess, argparse, urllib.parse

# The Windows console defaults to cp1252, which mangles the box-drawing and
# arrow characters in the reports. Force UTF-8 where the stream supports it.
for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass

# ---- per-repo configuration -------------------------------------------------
# The only block that differs between repositories; everything below is generic.
ORG = "https://dev.azure.com/comwenga"
PROJ = "000"
PROJ_ID = "d3ad71c0-1c08-4620-b1ae-902b06d73904"
REPOS = {
    "identity": "b2da36b8-f58d-4980-b6e8-1b0359cb153a",   # centauri.identity
}
DEFAULT_REPO = "identity"
DEFAULT_AREA = "000\\Centauri Identity"
DEFAULT_ITER = "000\\Centauri Identity"
# -----------------------------------------------------------------------------

TERMINAL = {"Closed", "Removed", "Resolved", "Completed", "Inactive", "Done"}

_PAT_FILE = os.path.expanduser("~/.ado_pat")
if not os.path.exists(_PAT_FILE):
    raise SystemExit(
        f"No Azure DevOps PAT found at {_PAT_FILE}. "
        "Create one with vso.work_write + vso.code scopes and write it to that file."
    )
PAT = open(_PAT_FILE).read().strip()


def _curl(method, url, body=None, ctype="application/json"):
    a = ["curl", "-s", "-u", f":{PAT}", "-X", method, url]
    if body is not None:
        a += ["-H", f"Content-Type: {ctype}", "-d", body]
    a += ["-w", "\n%{http_code}"]
    out = subprocess.run(a, capture_output=True, encoding="utf-8", errors="replace").stdout
    text, _, code = out.rpartition("\n")
    return text, code.strip()


def _json(text):
    try:
        return json.loads(text)
    except Exception:
        return None


# ---- work-item helpers -------------------------------------------------------

def wi_create(wtype, fields):
    ops = [{"op": "add", "path": f"/fields/{k}", "value": v} for k, v in fields.items()]
    url = f"{ORG}/{PROJ}/_apis/wit/workitems/${urllib.parse.quote(wtype)}?api-version=7.0"
    t, c = _curl("PATCH", url, json.dumps(ops), "application/json-patch+json")
    return _json(t), c, t


def wi_patch(wid, ops):
    url = f"{ORG}/{PROJ}/_apis/wit/workitems/{wid}?api-version=7.0"
    t, c = _curl("PATCH", url, json.dumps(ops), "application/json-patch+json")
    return _json(t), c, t


def wi_get_batch(ids, expand="relations"):
    """GET work items with relations (chunks of 200)."""
    out = {}
    for i in range(0, len(ids), 200):
        chunk = ",".join(str(x) for x in ids[i:i + 200])
        url = f"{ORG}/{PROJ}/_apis/wit/workitems?ids={chunk}&$expand={expand}&api-version=7.0"
        t, c = _curl("GET", url)
        d = _json(t) or {}
        for w in d.get("value", []):
            out[w["id"]] = w
    return out


def wiql_ids(where):
    q = {"query": f"SELECT [System.Id] FROM WorkItems WHERE {where}"}
    t, c = _curl("POST", f"{ORG}/{PROJ}/_apis/wit/wiql?api-version=7.0", json.dumps(q))
    d = _json(t) or {}
    return [w["id"] for w in d.get("workItems", [])]


def artifact_relation(kind, repo_key, ref):
    rid = REPOS[repo_key]
    if kind == "branch":
        uri = f"vstfs:///Git/Ref/{PROJ_ID}%2F{rid}%2FGB{ref}"; name = "Branch"
    elif kind == "commit":
        uri = f"vstfs:///Git/Commit/{PROJ_ID}%2F{rid}%2F{ref}"; name = "Fixed in Commit"
    elif kind == "pr":
        uri = f"vstfs:///Git/PullRequestId/{PROJ_ID}%2F{rid}%2F{ref}"; name = "Pull Request"
    elif kind == "build":
        uri = f"vstfs:///Build/Build/{ref}"; name = "Integrated in build"
    else:
        raise SystemExit(f"unknown link kind: {kind}")
    return {"rel": "ArtifactLink", "url": uri, "attributes": {"name": name}}


# ---- verbs -------------------------------------------------------------------

def _dor_warn(label, missing):
    # Definition of Ready is WARN-only (not blocking); `audit` tracks the gaps.
    if missing:
        print(f"  ⚠ DoR: {label} missing {', '.join(missing)} — set before sprint planning (warn-only).")


def _task_desc(args):
    # The rich, self-contained description from explicit context/scope/done.
    # Returns None when none were supplied (drives the DoR warn).
    parts = []
    if args.context: parts.append(f"<b>Context:</b> {args.context}")
    if args.scope:   parts.append(f"<b>Scope:</b> {args.scope}")
    if args.done:    parts.append(f"<b>Done when:</b> {args.done}")
    return "<br>".join(parts) if parts else None


def _task_desc_fallback(args):
    # Never create a Task with a blank description. When the rich
    # context/scope/done isn't supplied, synthesize one from the Task title and
    # its parent Requirement (title + acceptance criteria) so the Task still
    # carries enough to act on. The DoR warn (below) still nudges toward the
    # richer, hand-written form.
    parts = [f"<b>Scope:</b> {args.task}",
             f"<b>Parent requirement:</b> {args.req}"]
    if args.ac:
        parts.append(f"<b>Acceptance criteria:</b> {args.ac}")
    parts.append("<i>Auto-generated from the parent Requirement — no "
                 "--context/--scope/--done supplied. Refine before sprint planning.</i>")
    return "<br>".join(parts)


def cmd_ensure(args):
    # Create a Requirement under the Feature, then a Task under the Requirement.
    # Definition of Ready: Requirement needs AC + Size + tags; Task needs a
    # context/scope/done description + Original Estimate (hours) + tags. Warn-only.
    parent_url = f"{ORG}/{PROJ_ID}/_apis/wit/workItems/{args.feature}"
    rfields = {
        "System.Title": args.req,
        "System.AreaPath": args.area, "System.IterationPath": args.iter,
    }
    if args.ac:
        rfields["Microsoft.VSTS.Common.AcceptanceCriteria"] = args.ac
    if args.size is not None:
        rfields["Microsoft.VSTS.Scheduling.Size"] = args.size      # story points
    if args.tags:
        rfields["System.Tags"] = args.tags
    req, c, raw = wi_create("Requirement", rfields)
    if not req:
        print("ERR create requirement", c, raw[:200]); return 1
    wi_patch(req["id"], [{"op": "add", "path": "/relations/-",
              "value": {"rel": "System.LinkTypes.Hierarchy-Reverse", "url": parent_url}}])
    print(f"Requirement #{req['id']} under Feature #{args.feature}")
    _dor_warn(f"Requirement #{req['id']}", [n for n, v in
              [("acceptance criteria", args.ac), ("size (points)", args.size), ("tags", args.tags)] if not v])
    if args.task:
        treq_url = f"{ORG}/{PROJ_ID}/_apis/wit/workItems/{req['id']}"
        rich = _task_desc(args)                       # explicit context/scope/done (or None)
        tfields = {"System.Title": args.task, "System.AreaPath": args.area, "System.IterationPath": args.iter}
        # Always carry a description: the rich one if supplied, else a fallback
        # synthesized from the parent Requirement — never create a blank Task.
        tfields["System.Description"] = rich or _task_desc_fallback(args)
        if args.estimate is not None:
            tfields["Microsoft.VSTS.Scheduling.OriginalEstimate"] = args.estimate   # hours
        if args.tags:
            tfields["System.Tags"] = args.tags
        task, c2, raw2 = wi_create("Task", tfields)
        if task:
            wi_patch(task["id"], [{"op": "add", "path": "/relations/-",
                      "value": {"rel": "System.LinkTypes.Hierarchy-Reverse", "url": treq_url}}])
            print(f"Task #{task['id']} under Requirement #{req['id']}"
                  + ("" if rich else " (description auto-generated from parent — refine before planning)"))
            # DoR warn still keys on the *rich* description, so the nudge toward a
            # hand-written context/scope/done survives the always-on fallback.
            _dor_warn(f"Task #{task['id']}", [n for n, v in
                      [("description (context/scope/done)", rich), ("estimate (hours)", args.estimate), ("tags", args.tags)] if not v])
    return 0


def cmd_link(args):
    for spec in (args.pr or []):
        repo, ref = spec.split(":", 1)
        rel = artifact_relation("pr", repo, ref)
        _, c, raw = wi_patch(args.wi, [{"op": "add", "path": "/relations/-", "value": rel}])
        print(f"  #{args.wi} <- PR {spec} [{c}]" + ("" if c.startswith("2") else " " + raw[:120]))
    for spec in (args.branch or []):
        repo, ref = spec.split(":", 1)
        rel = artifact_relation("branch", repo, ref)
        _, c, raw = wi_patch(args.wi, [{"op": "add", "path": "/relations/-", "value": rel}])
        print(f"  #{args.wi} <- branch {spec} [{c}]")
    for spec in (args.commit or []):
        repo, ref = spec.split(":", 1)
        rel = artifact_relation("commit", repo, ref)
        _, c, raw = wi_patch(args.wi, [{"op": "add", "path": "/relations/-", "value": rel}])
        print(f"  #{args.wi} <- commit {spec[:24]} [{c}]")
    for b in (args.build or []):
        rel = artifact_relation("build", DEFAULT_REPO, b)
        _, c, raw = wi_patch(args.wi, [{"op": "add", "path": "/relations/-", "value": rel}])
        print(f"  #{args.wi} <- build {b} [{c}]")
    return 0


# CMMI advances one step at a time: a work item cannot jump Proposed -> Resolved.
# ADO rejects the skip with "the value 'X' is not in the list of supported values",
# which reads like the state is invalid when it is really the *transition* that is.
STATE_ORDER = ["Proposed", "Active", "Resolved", "Closed"]


def _transition_path(current, target):
    """States to walk through, inclusive of the target.

    Returns just [target] when either end is off the linear path (Removed, or an
    unrecognised custom state) and lets ADO arbitrate.
    """
    if current not in STATE_ORDER or target not in STATE_ORDER:
        return [target]

    here, there = STATE_ORDER.index(current), STATE_ORDER.index(target)
    if here == there:
        return []
    # A plain slice with a negative step and stop=-1 does not mean "through
    # index 0" in Python - -1 is index len-1, so walking backward to Proposed
    # (index 0) needs the None sentinel, not the naive here+step:there+step form.
    step = 1 if there > here else -1
    stop = there + step
    return STATE_ORDER[here + step: stop if stop >= 0 else None: step]


def _wi_state(wid):
    t, _ = _curl("GET", f"{ORG}/{PROJ}/_apis/wit/workitems/{wid}?fields=System.State&api-version=7.0")
    return ((_json(t) or {}).get("fields") or {}).get("System.State")


def cmd_state(args):
    def build(to, include_reason, include_comment):
        ops = [{"op": "add", "path": "/fields/System.State", "value": to}]
        if args.reason and include_reason:
            ops.append({"op": "add", "path": "/fields/System.Reason", "value": args.reason})
        if args.comment and include_comment:
            ops.append({"op": "add", "path": "/fields/System.History", "value": args.comment})
        return ops

    current = _wi_state(args.wi)
    path = _transition_path(current, args.to) if current else [args.to]

    if not path:
        print(f"  #{args.wi} already {args.to}")
        return 0

    for i, to in enumerate(path):
        final = i == len(path) - 1
        # Reason and comment describe the destination, so only stamp them on the
        # last hop; intermediate steps are bookkeeping.
        _, c, raw = wi_patch(args.wi, build(to, final, final))
        note = ""
        if not c.startswith("2") and final and args.reason and "Reason" in raw:
            # CMMI restricts the System.Reason vocabulary per transition; the
            # supplied reason is not valid here. Retry with the transition's
            # default so the state change still lands (provenance is in --comment).
            _, c, raw = wi_patch(args.wi, build(to, False, True))
            note = " (reason omitted — not valid for this transition)"
        if not final:
            note += " (intermediate)"
        print(f"  #{args.wi} -> {to} [{c}]{note}" + ("" if c.startswith("2") else " " + raw[:160]))
        if not c.startswith("2"):
            return 1
    return 0


def cmd_audit(args):
    area = args.area
    where = "[System.TeamProject] = @project"
    if area:
        where += f" AND [System.AreaPath] UNDER '{area}'"
    ids = wiql_ids(where + " AND [System.WorkItemType] IN ('Epic','Feature','Requirement','Task','Bug')")
    items = wi_get_batch(ids)
    kids = {}  # parent id -> [child ids]
    def has_artifact(w):
        return any(r.get("rel") == "ArtifactLink" for r in (w.get("relations") or []))
    for w in items.values():
        for r in (w.get("relations") or []):
            if r.get("rel") == "System.LinkTypes.Hierarchy-Forward":
                cid = int(r["url"].rsplit("/", 1)[-1])
                kids.setdefault(w["id"], []).append(cid)
    def typ(w): return w["fields"].get("System.WorkItemType")
    def st(w):  return w["fields"].get("System.State")
    feats = [w for w in items.values() if typ(w) == "Feature"]
    reqs = [w for w in items.values() if typ(w) == "Requirement"]
    print(f"=== Traceability audit ({area or 'whole project'}) — {len(items)} items in scope ===")
    print("\n[Features missing child Requirements]")
    for w in feats:
        childreqs = [c for c in kids.get(w["id"], []) if typ(items.get(c, {"fields": {}})) == "Requirement"]
        if not childreqs:
            print(f"  #{w['id']} [{st(w)}] {w['fields']['System.Title'][:60]}")
    print("\n[Requirements missing child Tasks]")
    for w in reqs:
        childtasks = [c for c in kids.get(w["id"], []) if typ(items.get(c, {"fields": {}})) == "Task"]
        if not childtasks:
            print(f"  #{w['id']} [{st(w)}] {w['fields']['System.Title'][:60]}")
    print("\n[Requirements/Tasks with NO code artifact link]")
    for w in items.values():
        if typ(w) in ("Requirement", "Task") and st(w) not in TERMINAL and not has_artifact(w):
            print(f"  #{w['id']} {typ(w):11} [{st(w)}] {w['fields']['System.Title'][:55]}")
    print("\n[Definition-of-Ready gaps (open backlog items)]")
    for w in items.values():
        t, s, f = typ(w), st(w), w["fields"]
        if s in TERMINAL:
            continue
        miss = []
        if t == "Requirement":
            if not f.get("Microsoft.VSTS.Common.AcceptanceCriteria"): miss.append("AC")
            if f.get("Microsoft.VSTS.Scheduling.Size") in (None, ""): miss.append("size")
            if not f.get("System.Tags"): miss.append("tags")
        elif t == "Task":
            if not f.get("System.Description"): miss.append("description")
            if f.get("Microsoft.VSTS.Scheduling.OriginalEstimate") in (None, ""): miss.append("estimate")
            if not f.get("System.Tags"): miss.append("tags")
        else:
            continue
        if miss:
            print(f"  #{w['id']} {t:11} [{s}] missing: {', '.join(miss):28} | {f['System.Title'][:42]}")

    # PR side: recent merged PRs with no linked work item
    print(f"\n[Recent merged PRs with NO linked work item] (top {args.prs} per repo)")
    for rk in REPOS:
        t, c = _curl("GET", f"{ORG}/{PROJ}/_apis/git/repositories/{REPOS[rk]}/pullrequests?searchCriteria.status=completed&$top={args.prs}&api-version=7.0")
        for p in (_json(t) or {}).get("value", []):
            pid = p["pullRequestId"]
            tw, cw = _curl("GET", f"{ORG}/{PROJ}/_apis/git/repositories/{REPOS[rk]}/pullRequests/{pid}/workitems?api-version=7.0")
            n = (_json(tw) or {}).get("count", 0)
            if not n:
                print(f"  {rk} !{pid}  {p['title'][:60]}")
    return 0


def main():
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    a = sub.add_parser("audit"); a.add_argument("--area", default=DEFAULT_AREA); a.add_argument("--prs", type=int, default=8)
    e = sub.add_parser("ensure"); e.add_argument("--feature", required=True); e.add_argument("--req", required=True)
    e.add_argument("--task"); e.add_argument("--ac"); e.add_argument("--area", default=DEFAULT_AREA); e.add_argument("--iter", default=DEFAULT_ITER)
    e.add_argument("--size", type=float, help="Requirement story points (Size)")
    e.add_argument("--estimate", type=float, help="Task Original Estimate (hours)")
    e.add_argument("--tags", help="semicolon-separated tags")
    e.add_argument("--context"); e.add_argument("--scope"); e.add_argument("--done")
    l = sub.add_parser("link"); l.add_argument("--wi", required=True)
    l.add_argument("--pr", action="append"); l.add_argument("--branch", action="append")
    l.add_argument("--commit", action="append"); l.add_argument("--build", action="append")
    s = sub.add_parser("state"); s.add_argument("--wi", required=True); s.add_argument("--to", required=True)
    s.add_argument("--reason"); s.add_argument("--comment")
    args = ap.parse_args()
    return {"audit": cmd_audit, "ensure": cmd_ensure, "link": cmd_link, "state": cmd_state}[args.cmd](args)


if __name__ == "__main__":
    sys.exit(main() or 0)
