"""Check owner access and restore an isolated save through the production HTTP stack."""
from hashlib import sha256
import json
from pathlib import Path
import shutil
import sys

smoke = Path(sys.argv[1]).resolve()
source = smoke.read_text(encoding="utf-8").split("\ntry:\n    start(1)", 1)[0]
probe = {"__file__": str(smoke)}
exec(compile(source, str(smoke), "exec"), probe)

try:
    probe["start"](1)
    request = probe["request"]
    a, pilot = probe["account"]("OperationsA", "Operations Pilot")
    b, wing = probe["account"]("OperationsB", "Operations Wing")
    ship = request(pilot + "/kern/claim", a, {})["state"]["shipId"]
    checks = [
        ("character", ""), ("ship", f"/ships/{ship}"),
        ("edenWarehouse", "/new-eden/logistics"), ("stationCargo", "/meridian/logistics"),
        ("stationOverview", "/meridian/overview"), ("productionOrders", "/ship-production/orders"),
    ]
    statuses = {}
    for label, route in checks:
        request(pilot + route, a, status=200)
        request(pilot + route, status=401)
        request(pilot + route, b, status=404)
        statuses[label] = {"owner": 200, "anonymous": 401, "independentAccount": 404}

    # On Windows, terminate() abruptly stops the disposable server process.
    probe["stop"]()
    state = probe["state_dir"]
    original = state / "players.json"
    backup = state / "players.backup.json"
    restored = state / "players.restored.json"
    for src, dst in [(original, backup), (backup, restored)]:
        with src.open("rb") as reader, dst.open("xb") as writer:
            shutil.copyfileobj(reader, writer)
    checksum = sha256(original.read_bytes()).hexdigest()
    assert checksum == sha256(backup.read_bytes()).hexdigest() == sha256(restored.read_bytes()).hexdigest()

    probe["start"](2, {"Storage__Path": str(restored)})
    assert request("/health")["status"] == "ok"
    request(pilot, a, status=200)
    request(wing, b, status=200)
    assert request(pilot + "/kern", a)["state"]["shipId"] == ship
    assert request(pilot + "/kern/claim", a, {})["state"]["shipId"] == ship
    request(pilot + f"/ships/{ship}", b, status=404)
    assert checksum == sha256(backup.read_bytes()).hexdigest() == sha256(original.read_bytes()).hexdigest()

    evidence = {
        "ownerChecks": statuses, "backupSha256": checksum,
        "preStartRestoreByteIdentical": True, "originalAndBackupUnchangedAfterRestore": True,
        "restoredAccounts": 2, "restoredShipId": ship, "repeatedClaimSameShip": True,
    }
    Path(sys.argv[2]).write_text(json.dumps(evidence, indent=2) + "\n", encoding="utf-8")
finally:
    probe["stop"]()
