#!/usr/bin/env python3
"""
refresh-rep-contracts.py — rebuild SC Tools data/rep-contracts.json from the
public Star Citizen Wiki API (https://api.star-citizen.wiki).

What it does
  * Pulls every faction (/api/factions + each faction detail for its reputation
    ladder) and every mission (/api/missions, plus the detail record of each
    released mission for guild prerequisites, hauling orders and reward items).
  * Keeps the hand-curated content of the existing rep-contracts.json intact:
    the original factions (ids, OCR aliases, Delphi-calibrated ladders and
    thresholds), the original contracts (ids, hand-checked rep payouts, board
    tabs) and the goal presets (MISC Pelican). Curated contracts are placed
    first so the Game.log watcher keeps matching them exactly as before.
  * Adds every other reputation faction / guild and every released mission that
    grants reputation (plus released missions that award a ship), grouped so
    that copies of the same contract (variants, repeats across systems) show up
    as one entry.
  * Also adds the allow-listed released story chains and permanent sandbox
    activities that list no reputation gain (Jorrit Dossier / Onyx Facility,
    Gilly's Combat Gauntlet, InterSec Vanduul chain, classic named-NPC stories,
    Hathor PAF / OLP, QV Breaker Station) as +0 rep contracts. See
    STORY_SANDBOX_RULES. Temporary events, Wikelo barter, racing tracks,
    tutorials and ICC_ placeholders stay excluded.
  * Writes the same schemaVersion 1 layout the v3.1 Rep tab reads.

Notes
  * The Wiki API lists Guild-scope reputation gains but leaves their "amount"
    empty (as of 5.0.0-LIVE). Those rewards are written as 0 and the contract
    gets a note, unless a hand-curated contract already covers it.
  * Standard library only. Responses are cached under --cache-dir.

Usage
  python3 scripts/refresh-rep-contracts.py                 # refresh data/rep-contracts.json
  python3 scripts/refresh-rep-contracts.py --out /tmp/x.json
  python3 scripts/refresh-rep-contracts.py --offline       # reuse cached API responses
  python3 scripts/refresh-rep-contracts.py --version 5.0.0-LIVE.13486822
"""
import argparse
import concurrent.futures as cf
import datetime as dt
import hashlib
import json
import os
import re
import shutil
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

API = "https://api.star-citizen.wiki"
UA = "SC-Tools-data-refresh/1.0 (local data build)"
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

GUILD_NAMES = {
    "Mercenary Guild",
    "Interstellar Transport Guild",
    "United Resource Workers",
    "Academy of Science",
    "Imperial Sports Federation",
}
# Reward-faction labels that point at a differently named faction record.
REWARD_FACTION_ALIASES = {
    "miles eckhart": "Eckhart Security",
    "tecia pacheco": 'Tecia "Twitch" Pacheco',
}
# Factions the Wiki marks has_reputation=false but that still hand out contracts
# (security / bounty departments) — listed so the Rep tab knows about them.
EXTRA_NO_REP_FACTIONS = {
    "BlacJac",
    "Crusader Security",
    "Hurston Security",
    "MT Protection Services",    "Nine Tails",
}
SKIP_FACTION_NAMES = {"Civilian", "Security", "Nyx I"}
EXTRA_ALIASES = {
    "BlacJac": ["BlacJac Security"],
}


def build_alias_index(factions):
    idx = []
    for f in factions:
        for a in [f["name"], f["id"]] + list(f.get("ocrAliases") or []):
            idx.append((norm(a), f["name"].lower()))
    return idx


_ALIAS_INDEX = []


def alias_claimed(alias, own_name):
    a = norm(alias)
    for other, owner in _ALIAS_INDEX:
        if owner == own_name.lower() or len(other) < 5:
            continue
        if a == other or a in other or other in a:
            return True
    return False



def base_faction_name(name):
    return re.sub(r"\s*\((Hauling|Standing|Security|Bounty Hunting|Prestige|Barter & Trade)\)\s*$", "", name or "", flags=re.I).strip()


def clean_description(raw, max_len=650):
    if not raw or not isinstance(raw, str):
        return ""
    s = re.sub(r"</?EM\d+>", "", raw, flags=re.I)
    s = re.sub(r"<[^>]+>", "", s)
    s = s.replace("\r\n", "\n").replace("\r", "\n")
    s = re.sub(r"[ \t]+\n", "\n", s)
    s = re.sub(r"\n{3,}", "\n\n", s).strip()
    if len(s) > max_len:
        cut = s[:max_len]
        for sep in ("\n\n", ". ", "! ", "? ", "\n", " "):
            idx = cut.rfind(sep)
            if idx >= max_len // 2:
                cut = cut[: idx + (1 if sep in (". ", "! ", "? ") else 0)]
                break
        s = cut.rstrip() + "…"
    return s


def extract_detail_fields(d, story_label=None):
    out = {}
    giver = (d.get("mission_giver") or "").strip()
    if giver and not is_placeholder(giver) and not giver.startswith("~"):
        out["missionGiver"] = giver
    mtype = (d.get("mission_type") or "").strip()
    if mtype and not is_placeholder(mtype):
        out["missionType"] = mtype
    desc = clean_description(d.get("description") or "")
    if desc:
        out["description"] = desc
    rmin = d.get("reward_min")
    rmax = d.get("reward_max")
    if isinstance(rmin, (int, float)) and rmin > 0:
        out["rewardMin"] = int(rmin)
    if isinstance(rmax, (int, float)) and rmax > 0:
        out["rewardMax"] = int(rmax)
    if out.get("rewardMin") or out.get("rewardMax"):
        cur = (d.get("reward_currency") or "aUEC").strip()
        out["rewardCurrency"] = "aUEC" if cur.upper() == "UEC" else cur
    leg = (d.get("legality_label") or "").strip()
    if not leg and d.get("illegal"):
        leg = "Illegal"
    if leg:
        out["legality"] = leg
    if d.get("has_combat"):
        out["hasCombat"] = True
    if d.get("shareable") is False:
        out["shareable"] = False
    tlim = d.get("time_to_complete_minutes")
    if isinstance(tlim, (int, float)) and tlim > 0:
        out["timeLimitMinutes"] = int(tlim)
    cd = d.get("cooldown_label") or d.get("cooldown")
    if isinstance(cd, str) and cd.strip() and not is_placeholder(cd):
        out["cooldown"] = cd.strip()
    elif isinstance(cd, (int, float)) and cd > 0:
        out["cooldown"] = f"{int(cd)}s"
    chain_bits = []
    if story_label:
        chain_bits.append(story_label)
    if d.get("has_chain"):
        chain_bits.append("Part of a mission chain")
    if d.get("once_only"):
        chain_bits.append("One-time contract")
    if chain_bits:
        out["chainInfo"] = " • ".join(chain_bits)
    wurl = (d.get("web_url") or "").strip()
    if wurl:
        out["wikiUrl"] = wurl
    return out

BAD_TEXT = re.compile(r"PLACEHOLDER|UNINITIALIZED|^\s*$", re.I)
BOARD_TAB_CODES = {"L": "Local", "R": "Regional", "G": "Global", "S": "Intra-System"}
BOARD_GUILD_CODES = {
    "MG": "Mercenary Guild",
    "ITG": "Interstellar Transport Guild",
    "URW": "United Resource Workers",
    "URWG": "United Resource Workers",
    "AOS": "Academy of Science",
}


# ----------------------------------------------------------------- story / sandbox chains
# Released missions whose game data lists no reputation gain, but that are part of a
# permanent story chain or a permanent sandbox activity (Hathor PAF/OLP, QV Breaker
# Station). They are added with +0 rep so they can be browsed and logged without
# changing the Rep Planner. Temporary events (XenoThreat, Alliance Aid / CleanAir,
# Siege of Orison, Invictus / Fleet Week, Discovery Month), Wikelo barter
# (TheCollector_*), Wildstar Racing tracks, tutorials and unfinished ICC_ placeholder
# templates are intentionally not listed here.
# Each rule: (debug_name matcher, board faction id, board faction name used when the
# faction has to be created, chain label).
STORY_SANDBOX_RULES = [
    (re.compile(r"^Hockrow_FacilityDelve_", re.I), "hockrow-agency", "Hockrow Agency", "Story: Jorrit Dossier / Onyx Facility"),
    (re.compile(r"^Hockrow_ASD_ResourceGathering$", re.I), "hockrow-agency", "Hockrow Agency", "Story: Jorrit Dossier / Onyx Facility"),
    (re.compile(r"^GillysPilotSchool_Mission0[1-8]$", re.I), "gillys-flight-school", "Gilly's Flight School", "Story: Gilly's Combat Gauntlet"),
    (re.compile(r"^IDS_ResourceGathering_(CryoP_Blue|CryoP|Tech)$", re.I), "intersec-defense-solutions", "Intersec Defense Solutions", "Story: InterSec Vanduul chain"),
    (re.compile(r"^PU_Collect_Covalex_Personal_", re.I), "covalex", "Covalex", "Story: Covalex personal delivery"),
    (re.compile(r"^PU_ConstantineHurston_Invite$", re.I), "hurston-dynamics", "Hurston Dynamics", "Story: Constantine Hurston intro"),
    (re.compile(r"^PU_MilesEckhart_Legal_Intro_Invite$", re.I), "eckhart-security", "Eckhart Security", "Story: Miles Eckhart intro"),
    (re.compile(r"^PU_WallaceKlim_Intro$", re.I), "wallace-klim", "Wallace Klim", "Story: Wallace Klim intro"),
    (re.compile(r"^(LawlessSalvage_Clovus|PU_SalvageContractor_Lawless)$", re.I), "clovus-darneely", "Clovus Darneely", "Story: Clovus Darneely"),
    (re.compile(r"^(Ruto_MissingPersonSpace|PU_GhostHollow_Information)$", re.I), "ruto", "Ruto", "Story: Ruto / Ghost Hollow"),
    (re.compile(r"^PU_HijackedShip_890_Stanton4$", re.I), "northrock-service-group", "Northrock Service Group", "Story: 890 Jump boarding"),
    (re.compile(r"^RetakeKareah$", re.I), "crusader-industries", "Crusader Industries", "Story: Security Post Kareah"),
    (re.compile(r"^PU_ShipHijacked_Rclmr_(Unlawfull_Delivery|Retrieve_Datapad)$", re.I), "independent-story", "Independent Story Missions", "Story: Reclaimer Breach & Steal"),
    (re.compile(r"^Foxwell_(PAF|OLP)_HaulCargo_", re.I), "foxwell-enforcement", "Foxwell Enforcement", "Sandbox: Hathor PAF / OLP"),
    (re.compile(r"^Headhunters_(PAF|OLP)_Eliminate", re.I), "headhunters", "Headhunters", "Sandbox: Hathor PAF / OLP"),
    (re.compile(r"^RCD_(Exclusive|Contested)$", re.I), "shubin-interstellar", "Shubin Interstellar", "Sandbox: QV Breaker Station"),
]
STORY_EXCLUDE = re.compile(
    r"^(ICC_|TheCollector_|CleanAir_|TimeTrial_|WildstarRacing_)|XenoThreat|SiegeOfOrison|Siege_Of_Orison|Invictus|FleetWeek|DiscoveryMonth|Tutorial",
    re.I,
)


def story_sandbox_rule(detail):
    """Return (faction_id, faction_name, chain_label) if this released mission is an
    allow-listed story / permanent sandbox contract, else None."""
    debug = (detail.get("debug_name") or "").strip()
    if not debug or STORY_EXCLUDE.search(debug):
        return None
    title = detail.get("title") or ""
    if STORY_EXCLUDE.search(title) and "Tutorial" in title:
        return None
    for rx, fid, fname, label in STORY_SANDBOX_RULES:
        if rx.search(debug):
            return fid, fname, label
    return None


# ----------------------------------------------------------------- HTTP / cache
class Client:
    def __init__(self, cache_dir, offline=False, version=None, delay=0.15):
        self.cache_dir = cache_dir
        self.offline = offline
        self.version = version
        self.delay = delay
        os.makedirs(cache_dir, exist_ok=True)

    def get(self, path, params=None):
        params = dict(params or {})
        if self.version and not path.startswith("/api/game-versions"):
            params.setdefault("version", self.version)
        url = API + path
        if params:
            url += ("&" if "?" in url else "?") + urllib.parse.urlencode(params)
        key = hashlib.sha1(url.encode()).hexdigest() + ".json"
        cpath = os.path.join(self.cache_dir, key)
        if self.offline:
            with open(cpath, encoding="utf-8") as f:
                return json.load(f)
        last = None
        for attempt in range(6):
            try:
                req = urllib.request.Request(url, headers={"User-Agent": UA, "Accept": "application/json"})
                with urllib.request.urlopen(req, timeout=90) as r:
                    body = r.read()
                data = json.loads(body)
                with open(cpath, "wb") as f:
                    f.write(body)
                time.sleep(self.delay)
                return data
            except urllib.error.HTTPError as e:
                last = e
                if e.code == 404:
                    raise
                time.sleep((5 if e.code == 429 else 1.5) * (attempt + 1))
            except Exception as e:  # network hiccup
                last = e
                time.sleep(1.5 * (attempt + 1))
        raise RuntimeError(f"GET {url} failed: {last}")

    def paged(self, path, size=200):
        page, out = 1, []
        while True:
            d = self.get(path, {"page[size]": size, "page[number]": page})
            out.extend(d.get("data") or [])
            meta = d.get("meta") or {}
            if page >= int(meta.get("last_page") or 1):
                return out
            page += 1


# ----------------------------------------------------------------- helpers
def slug(s):
    s = s.lower().replace("&", " and ")
    s = re.sub(r"[^a-z0-9]+", "-", s)
    return s.strip("-")


def norm(s):
    return re.sub(r"[^A-Z0-9]", "", (s or "").upper())


def base_title(name):
    return re.sub(r"\s*\((Global|Local|Regional|Intra-System)\)\s*$", "", name or "").strip()


def is_placeholder(s):
    return s is None or bool(BAD_TEXT.search(str(s)))


def ladder_from_api(detail):
    lad = (detail or {}).get("reputation_ladder") or {}
    st = lad.get("standings") or []
    neg = [s for s in st if (s.get("min_reputation") or 0) < 0]
    pos = sorted([s for s in st if (s.get("min_reputation") or 0) >= 0], key=lambda s: s.get("min_reputation") or 0)
    names, thr = [], []
    # Delphi shows a leading "Not Eligible" tile for hauling / bounty / security ladders.
    if any((s.get("display_name") or "") == "Not Eligible" for s in neg):
        names.append("Not Eligible")
        thr.append(0)
    for i, s in enumerate(pos):
        nm = s.get("display_name")
        if is_placeholder(nm):
            nm = f"Rank {len(names)}"
        names.append(nm)
        thr.append(int(s.get("min_reputation") or 0))
    return lad.get("scope_name"), lad.get("display_name"), names, thr


def board_info(debug):
    """Return (guild_name, board_tab) for guild career-board debug names."""
    parts = (debug or "").split("_")
    if not parts:
        return None, None
    head = parts[0]
    if head == "CB" and len(parts) >= 3:
        guild = BOARD_GUILD_CODES.get(parts[1])
        code = parts[3] if parts[1] == "ITG" and parts[2] == "Covalex" else parts[2]
        return guild, BOARD_TAB_CODES.get(code)
    if head in ("ITG", "MG", "URW"):
        guild = BOARD_GUILD_CODES.get(head)
        code = parts[2] if head == "ITG" and parts[1] == "Covalex" else parts[1]
        return guild, BOARD_TAB_CODES.get(code)
    return None, None


def ship_class(detail, title, debug):
    t = title or ""
    for word, cls in (("Large", "Large"), ("Medium", "Medium"), ("Small", "Small")):
        if re.search(r"\b" + word + r"\b", t):
            return cls
    orders = detail.get("hauling_orders") or []
    scu = [o.get("max_scu") for o in orders if isinstance(o.get("max_scu"), (int, float))]
    if scu:
        total = sum(scu)
        if total >= 200:
            return "Large"
        if total >= 33:
            return "Medium"
        return "Small"
    dn = debug or ""
    if re.search(r"(^|_)(Bulk)(_|$)", dn):
        return "Large"
    if re.search(r"(^|_)(XL)(_|$)", dn):
        return "Medium"
    if re.search(r"(^|_)(Large)(_|$)", dn):
        return "Large"
    if re.search(r"(^|_)(Medium)(_|$)", dn):
        return "Medium"
    if re.search(r"(^|_)(Small)(_|$)", dn):
        return "Small"
    return "Any"


def hauling_note(detail):
    orders = detail.get("hauling_orders") or []
    bits = []
    for o in orders:
        nm = o.get("name")
        if not nm or is_placeholder(nm):
            continue
        scu = o.get("max_scu")
        amt = o.get("max_amount")
        if isinstance(scu, (int, float)) and scu > 0:
            bits.append(f"{nm} {int(scu)} SCU")
        elif isinstance(amt, (int, float)) and amt > 0:
            bits.append(f"{nm} x{int(amt)}")
        else:
            bits.append(str(nm))
    seen, out = set(), []
    for b in bits:
        if b not in seen:
            seen.add(b)
            out.append(b)
    return ", ".join(out[:4])


# ----------------------------------------------------------------- main build
def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--data", default=os.path.join(REPO, "data", "rep-contracts.json"),
                    help="existing rep-contracts.json (curated source)")
    ap.add_argument("--curated", default=None,
                    help="curated baseline to merge from (default: --data if it exists)")
    ap.add_argument("--out", default=None, help="output path (default: --data)")
    ap.add_argument("--version", default=None, help="game version code, e.g. 5.0.0-LIVE.13486822 (default: API default)")
    ap.add_argument("--cache-dir", default=os.path.join(REPO, "scripts", ".wiki-cache"))
    ap.add_argument("--offline", action="store_true", help="only use cached API responses")
    ap.add_argument("--backup", default="/tmp/rep-contracts.json.bak")
    ap.add_argument("--no-backup", action="store_true")
    args = ap.parse_args()

    out_path = args.out or args.data
    baseline = os.path.join(os.path.dirname(os.path.abspath(__file__)), "rep-contracts.curated.json")
    curated_path = args.curated or (baseline if os.path.exists(baseline) else (args.data if os.path.exists(args.data) else None))
    curated = {"ladders": {}, "factions": [], "contracts": [], "goalPresets": []}
    if curated_path and os.path.exists(curated_path):
        with open(curated_path, encoding="utf-8") as f:
            curated = json.load(f)

    cli = Client(args.cache_dir, args.offline, args.version)
    versions = cli.get("/api/game-versions").get("data") or []
    default_version = next((v["code"] for v in versions if v.get("is_default")), "")
    game_version_code = args.version or default_version

    faction_list = cli.paged("/api/factions", 100)
    details = {}
    for f in faction_list:
        details[f["uuid"]] = cli.get("/api/factions/" + f["uuid"]).get("data") or f

    missions = cli.paged("/api/missions", 200)
    released = [m for m in missions if m.get("released") and not m.get("not_for_release")]

    def fetch_detail(m):
        return m["uuid"], cli.get("/api/missions/" + m["uuid"]).get("data") or m

    mdetail = {}
    with cf.ThreadPoolExecutor(3) as ex:
        for uuid, d in ex.map(fetch_detail, released):
            mdetail[uuid] = d

    versions_seen = {m.get("version") for m in missions if m.get("version")}
    if len(versions_seen) == 1:
        game_version_code = versions_seen.pop()

    # ------------------------------------------------ factions
    by_name = {}
    for uuid, d in details.items():
        by_name.setdefault(d["name"].strip().lower(), []).append(d)

    def pick_record(name):
        recs = by_name.get(name.strip().lower()) or []
        recs = sorted(recs, key=lambda r: (not r.get("has_reputation"), not r.get("reputation_ladder")))
        return recs[0] if recs else None

    ladders = dict(curated.get("ladders") or {})
    factions = [dict(f) for f in curated.get("factions") or []]
    curated_ids = {f["id"] for f in factions}
    id_by_faction_name = {}
    for f in factions:
        id_by_faction_name[f["name"].strip().lower()] = f["id"]
        bn = base_faction_name(f["name"]).lower()
        if bn and (bn not in id_by_faction_name or not f["id"].endswith("-standing")):
            id_by_faction_name[bn] = f["id"]
    uuid_to_id = {}

    def ladder_key_for(scope, names):
        sig = json.dumps(names)
        for k, v in ladders.items():
            if json.dumps(v) == sig:
                return k
        base = "wiki_" + slug(scope or "standing") + f"_{len(names)}"
        key, n = base, 2
        while key in ladders:
            key = f"{base}_{n}"
            n += 1
        ladders[key] = names
        return key

    _ALIAS_INDEX[:] = build_alias_index(factions)

    # map curated factions to API uuids (by name or base name, primary track wins)
    for f in factions:
        if f["id"].endswith("-standing"):
            continue
        bn = base_faction_name(f["name"]).lower()
        for key_name in {f["name"].strip().lower(), bn}:
            for d in by_name.get(key_name, []):
                uuid_to_id[d["uuid"]] = f["id"]

    mission_reward_names = set()
    for d in mdetail.values():
        for r in d.get("reputation_gained") or []:
            if r.get("faction"):
                mission_reward_names.add(r["faction"])

    candidates = []
    for name_lc, recs in by_name.items():
        name = recs[0]["name"].strip()
        if is_placeholder(name) or name.startswith("[PH]") or name in SKIP_FACTION_NAMES:
            continue
        rec = pick_record(name)
        has_rep = any(r.get("has_reputation") for r in recs)
        if not has_rep and name not in EXTRA_NO_REP_FACTIONS:
            continue
        candidates.append((name, rec))

    for name, rec in sorted(candidates, key=lambda x: x[0].lower()):
        if name.lower() in id_by_faction_name:
            continue
        fid = slug(name)
        if fid in curated_ids or any(f["id"] == fid for f in factions):
            fid = fid + "-2"
        scope, disp, names, thr = ladder_from_api(rec)
        verified = bool(names)
        note = ""
        if not names:
            names = list(ladders.get("standing_7") or [])
            thr = [0, 350, 750, 1650, 4800, 10250, 21150][: len(names)]
            key = "standing_7"
            note = "Wiki API lists no reputation ladder for this faction (has_reputation=false); standard Standing ladder assumed"
        else:
            key = ladder_key_for(scope, names)
            note = f"Wiki API {game_version_code} ladder ({scope})"
        if name in GUILD_NAMES or scope == "Guild":
            category = "Guild"
        elif scope == "Hauling":
            category = "Hauling"
        elif scope and "BountyHunter" in scope:
            category = "Bounty Hunting"
        elif scope and scope.startswith("Security"):
            category = "Security"
        elif disp and disp not in ("Standing",):
            category = disp
        else:
            category = "Standing"
        aliases = [name.upper()]
        short = re.sub(r"\s+(Interstellar|Incorporated|Holdings|Agency|Security|Club|Linehaul|Developments|Emporium|Hauling|Service Group|Defense Solutions|Racing|Industries|Dynamics)$", "", name).strip()
        if short and short.upper() != name.upper() and len(norm(short)) >= 5 and not alias_claimed(short, name):
            aliases.append(short.upper())
        for extra in EXTRA_ALIASES.get(name, []):
            if extra.upper() not in aliases and not alias_claimed(extra, name):
                aliases.append(extra.upper())
        _ALIAS_INDEX.extend((norm(a), name.lower()) for a in aliases)
        track = "Barter & Trade" if "wikelo" in name.lower() else category
        factions.append({
            "id": fid,
            "name": name,
            "track": track,
            "ocrAliases": aliases,
            "category": category,
            "ladder": key,
            "thresholdsVerified": verified,
            "thresholdNote": note,
            "rankThresholds": thr,
        })
        id_by_faction_name[name.lower()] = fid
        for d in by_name.get(name.lower(), []):
            uuid_to_id[d["uuid"]] = fid

    def faction_id_for(reward):
        fid = uuid_to_id.get(reward.get("faction_uuid"))
        if fid:
            return fid
        nm = (reward.get("faction") or "").strip()
        nm = REWARD_FACTION_ALIASES.get(nm.lower(), nm)
        return id_by_faction_name.get(nm.lower())

    # Story / sandbox chains: make sure every board faction they use exists.
    story_rules_by_uuid = {}
    for uuid, d in mdetail.items():
        rule = story_sandbox_rule(d)
        if rule:
            story_rules_by_uuid[uuid] = rule
    existing_ids = {f["id"] for f in factions}
    for fid, fname, _label in sorted(set(story_rules_by_uuid.values())):
        if fid in existing_ids or fname.lower() in id_by_faction_name:
            continue
        factions.append({
            "id": fid,
            "name": fname,
            "track": "Standing",
            "ocrAliases": [fname.upper()],
            "category": "Story",
            "ladder": "standing_7",
            "thresholdsVerified": False,
            "thresholdNote": "Story-mission giver with no Delphi reputation track in the Wiki API; standard Standing ladder shown for reference only",
            "rankThresholds": [0, 350, 750, 1650, 4800, 10250, 21150][: len(ladders.get("standing_7") or [0] * 7)],
        })
        existing_ids.add(fid)
        id_by_faction_name[fname.lower()] = fid


    # guild name -> id
    guild_id = {g: id_by_faction_name.get(g.lower()) for g in GUILD_NAMES}

    # ------------------------------------------------ contracts
    curated_contracts = [dict(c) for c in curated.get("contracts") or []]
    curated_contract_ids = {c["id"] for c in curated_contracts}

    usable = []
    for uuid, d in mdetail.items():
        title = (d.get("title") or "").strip()
        if is_placeholder(title):
            continue
        reps = d.get("reputation_gained") or []
        ship_reward = "misc-pelican" in json.dumps(d.get("reward_items") or []).lower()
        if not reps and not ship_reward:
            if uuid in story_rules_by_uuid:
                d = dict(d)
                d["_storyChain"] = story_rules_by_uuid[uuid]
                usable.append(d)
            continue
        usable.append(d)

    # Match curated contracts to their API record (same title, compatible board tab).
    matched_api = set()
    for c in curated_contracts:
        bt = base_title(c["name"])
        cands = [d for d in usable if (d.get("title") or "").strip() == bt and d["uuid"] not in matched_api]
        if "(Global)" in c["name"]:
            cands = [d for d in cands if board_info(d.get("debug_name"))[1] == "Global"]
        elif c.get("boardTab"):
            same_tab = [d for d in cands if board_info(d.get("debug_name"))[1] in (None, c["boardTab"])]
            cands = same_tab or cands
        reward_ids = {r["factionId"] for r in c.get("rewards") or []}
        def score(d):
            ids = {faction_id_for(r) for r in d.get("reputation_gained") or []}
            return len(ids & reward_ids)
        if cands:
            best = sorted(cands, key=lambda d: (-score(d), d.get("debug_name") or ""))[0]
            matched_api.add(best["uuid"])
            for k, v in extract_detail_fields(best).items():
                c.setdefault(k, v)

    groups = {}
    skipped_unknown_faction = set()
    for d in usable:
        if d["uuid"] in matched_api:
            continue
        title = d["title"].strip()
        debug = d.get("debug_name") or ""
        rewards = {}
        unknown = False
        order = []
        for r in d.get("reputation_gained") or []:
            fid = faction_id_for(r)
            if not fid:
                skipped_unknown_faction.add(r.get("faction"))
                continue
            amt = r.get("amount")
            if amt is None:
                unknown = True
                amt = 0
            if fid not in rewards:
                order.append(fid)
            rewards[fid] = rewards.get(fid, 0) + int(amt)
        ship_reward = "misc-pelican" in json.dumps(d.get("reward_items") or []).lower()
        story_chain = d.get("_storyChain")
        if not order and not ship_reward and not story_chain:
            continue

        bguild, btab = board_info(debug)
        rp = d.get("reputation_prerequisite") or {}
        fac = d.get("faction") or {}
        fac_id = uuid_to_id.get(fac.get("uuid")) or id_by_faction_name.get((fac.get("name") or "").lower())
        if bguild and guild_id.get(bguild):
            board_fid = guild_id[bguild]
        elif fac_id:
            board_fid = fac_id
        elif story_chain:
            board_fid = story_chain[0] if story_chain[0] in {f["id"] for f in factions} else id_by_faction_name.get(story_chain[1].lower(), story_chain[0])
        else:
            board_fid = order[0] if order else ""
        systems = sorted(d.get("star_systems") or [])
        if btab:
            tab = btab
        elif re.search(r"Local", debug) or (d.get("mission_type") or "") == "Hauling - Local":
            tab = "Local"
        elif len(systems) > 1 or "Interstellar" in debug:
            tab = "Global"
        else:
            tab = "Regional"

        # unlock requirement: guild/other prerequisite wins over the mission's own min standing
        unlock_fid, unlock_rep, unlock_rank = "", 0, ""
        if rp.get("faction"):
            unlock_fid = faction_id_for({"faction_uuid": rp.get("faction_uuid"), "faction": rp.get("faction")}) or ""
            ms = rp.get("min_standing") or {}
            unlock_rep = int(ms.get("min_reputation") or 0)
            unlock_rank = ms.get("name") or ""
        if not unlock_fid or unlock_rep <= 0:
            ms = d.get("min_standing") or {}
            own_rep = int(ms.get("min_reputation") or 0)
            own_fid = fac_id or (order[0] if order else board_fid)
            if story_chain and not fac_id and not order:
                own_fid = board_fid
            if own_rep > 0 or not unlock_fid:
                unlock_fid, unlock_rep, unlock_rank = own_fid, max(own_rep, 0), ms.get("name") or ""
        if is_placeholder(unlock_rank):
            unlock_rank = ""
        if unlock_rep < 0:
            unlock_rep = 0

        rw = tuple((fid, rewards[fid]) for fid in order)
        scls = ship_class(d, title, debug)
        key = (title, rw, tab, board_fid, unlock_fid, unlock_rep)
        g = groups.setdefault(key, {
            "title": title, "rewards": rw, "tab": tab, "board": board_fid, "unlock_fid": unlock_fid,
            "unlock_rep": unlock_rep, "unlock_rank": unlock_rank, "systems": set(), "debugs": [],
            "uuids": [], "count": 0, "unknown": False, "ship": set(), "notes": set(), "illegal": False,
            "solo": False, "once": True, "hidden": False, "type": d.get("mission_type") or "",
            "giver": set(), "ship_reward": False, "rmin": [], "rmax": [], "story": None, "sample": None,
        })
        if g["sample"] is None or (d.get("description") and not g["sample"].get("description")):
            g["sample"] = d
        if story_chain:
            g["story"] = story_chain[2]
        g["systems"].update(systems)
        g["debugs"].append(debug)
        g["uuids"].append(d["uuid"])
        g["count"] += 1 + int(d.get("variant_count") or 0)
        g["unknown"] = g["unknown"] or unknown
        g["ship"].add(scls)
        hn = hauling_note(d)
        if hn:
            g["notes"].add(hn)
        g["illegal"] = g["illegal"] or bool(d.get("illegal"))
        g["solo"] = g["solo"] or (d.get("shareable") is False)
        g["once"] = g["once"] and bool(d.get("once_only"))
        g["hidden"] = g["hidden"] or bool(d.get("hidden_in_mobiglas"))
        g["ship_reward"] = g["ship_reward"] or ship_reward
        if d.get("mission_giver") and not is_placeholder(d.get("mission_giver")) and not str(d.get("mission_giver")).startswith("~"):
            g["giver"].add(d["mission_giver"])
        if isinstance(d.get("reward_min"), (int, float)):
            g["rmin"].append(int(d["reward_min"]))
        if isinstance(d.get("reward_max"), (int, float)) and d.get("reward_max"):
            g["rmax"].append(int(d["reward_max"]))

    # Build generated contract objects
    name_of = {f["id"]: f["name"] for f in factions}
    gen = []
    used_ids = set(curated_contract_ids)
    title_counts = {}
    for key, g in groups.items():
        title_counts[g["title"]] = title_counts.get(g["title"], 0) + 1
    curated_titles = {base_title(c["name"]) for c in curated_contracts}

    for key in sorted(groups, key=lambda k: (name_of.get(groups[k]["board"], ""), groups[k]["title"], k[2], k[5])):
        g = groups[key]
        dbg = sorted(g["debugs"])[0] if g["debugs"] else sorted(g["uuids"])[0]
        cid = "wiki-" + slug(dbg)[:70]
        if cid in used_ids:
            cid = cid + "-" + sorted(g["uuids"])[0][:8]
        used_ids.add(cid)

        name = g["title"]
        if title_counts[g["title"]] > 1 or g["title"] in curated_titles:
            bits = []
            if g["board"] in {guild_id[x] for x in GUILD_NAMES if guild_id.get(x)}:
                bits.append(g["tab"])
            if g["systems"]:
                bits.append("/".join(g["systems"]))
            if g["unlock_rank"] and g["unlock_rep"] > 0:
                bits.append(g["unlock_rank"])
            if not bits:
                bits.append(slug(dbg).replace("-", " ")[:40])
            name = f"{g['title']} ({', '.join(bits)})"

        ships = g["ship"]
        ship = ships.pop() if len(ships) == 1 else "Any"

        loc = []
        board_name = name_of.get(g["board"], "")
        if g["board"] in {guild_id[x] for x in GUILD_NAMES if guild_id.get(x)}:
            bg, _ = board_info(sorted(g["debugs"])[0])
            giver = sorted(g["giver"])[0] if g["giver"] else ""
            loc.append(f"Guild Hall Career Board — {board_name}" + (f" ({giver})" if giver and giver != board_name else ""))
        else:
            giver = sorted(g["giver"])[0] if g["giver"] else board_name
            loc.append("mobiGlas" + (f" — {giver}" if giver else ""))
        if g["systems"]:
            loc.append("/".join(g["systems"]))
        if g["hidden"]:
            loc.append("hidden from mobiGlas")

        notes = []
        if g.get("story"):
            notes.append(g["story"])
        if g["type"]:
            notes.append(g["type"])
        if g["notes"]:
            notes.append("; ".join(sorted(g["notes"])[:2]))
        if g["illegal"]:
            notes.append("Illegal")
        if g["count"] > 1:
            notes.append(f"{g['count']} variants/copies grouped")
        if g["rmin"]:
            lo, hi = min(g["rmin"]), max(g["rmax"] or g["rmin"])
            notes.append(f"{lo:,}–{hi:,} aUEC" if hi > lo else f"{lo:,} aUEC")
        if g["unknown"]:
            notes.append("Rep amount not published by the Wiki API")
        if g.get("story") and not g["rewards"]:
            notes.append("No reputation gain listed in the game files (+0 rep)")
        if g["ship_reward"]:
            notes.append("Awards a ship")

        warn = []
        if g["solo"]:
            warn.append("Solo only (cannot be shared).")

        log = []
        if title_counts[g["title"]] == 1 and g["title"] not in curated_titles and "[" not in g["title"] and len(g["title"]) >= 10:
            log = [g["title"]]

        entry = {
            "id": cid,
            "name": name,
            "boardFactionId": g["board"],
            "boardTab": g["tab"],
            "location": " — ".join(loc),
            "shipClass": ship,
            "cargoNote": " • ".join(notes),
            "warning": " ".join(warn),
            "unlockFactionId": g["unlock_fid"],
            "unlockMinRep": g["unlock_rep"],
            "unlockRankName": g["unlock_rank"],
            "repeatable": not g["once"],
            "rewards": ([{"factionId": fid, "rep": rep} for fid, rep in g["rewards"]]
                        or ([{"factionId": g["board"], "rep": 0}] if g.get("story") and g["board"] else [])),
            "logPatterns": log,
        }
        if g.get("sample"):
            det = extract_detail_fields(g["sample"], story_label=g.get("story"))
            if g["rmin"]:
                det["rewardMin"] = min(g["rmin"])
                det["rewardMax"] = max(g["rmax"] or g["rmin"])
                det.setdefault("rewardCurrency", "aUEC")
            entry.update(det)
        gen.append(entry)

    # disambiguate any generated names that are still duplicated
    seen = {}
    for c in gen:
        seen[c["name"]] = seen.get(c["name"], 0) + 1
    counters = {}
    for c in gen:
        if seen[c["name"]] > 1:
            counters[c["name"]] = counters.get(c["name"], 0) + 1
            c["name"] = f"{c['name']} #{counters[c['name']]}"

    contracts = curated_contracts + gen

    game_short = re.sub(r"\.\d+$", "", game_version_code or "") or curated.get("gameVersion", "")
    out = {
        "schemaVersion": curated.get("schemaVersion", 1),
        "gameVersion": game_short,
        "updated": dt.date.today().isoformat(),
        "source": f"Star Citizen Wiki API ({API}), game version {game_version_code}; hand-curated factions, contracts and presets preserved",
        "ladders": ladders,
        "factions": factions,
        "contracts": contracts,
        "goalPresets": curated.get("goalPresets") or [],
    }

    if not args.no_backup and os.path.exists(out_path) and args.backup:
        if not os.path.exists(args.backup):
            shutil.copy2(out_path, args.backup)

    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    tmp = out_path + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(out, f, indent=2, ensure_ascii=False)
        f.write("\n")
    os.replace(tmp, out_path)

    guilds = [f["name"] for f in factions if f.get("category") == "Guild"]
    dual = sum(1 for c in contracts if len(c.get("rewards") or []) > 1)
    print(json.dumps({
        "out": out_path,
        "gameVersionCode": game_version_code,
        "factions": len(factions),
        "guilds": guilds,
        "contracts": len(contracts),
        "curatedContracts": len(curated_contracts),
        "generatedContracts": len(gen),
        "dualRepContracts": dual,
        "storySandboxContracts": sum(1 for c in gen if (c.get("cargoNote") or "").startswith(("Story:", "Sandbox:"))),
        "matchedCuratedToApi": len(matched_api),
        "releasedMissions": len(released),
        "unknownRewardFactions": sorted(x for x in skipped_unknown_faction if x),
        "bytes": os.path.getsize(out_path),
    }, indent=2))


if __name__ == "__main__":
    sys.exit(main())
