"""Capture public system state and HTTP status checks from a fresh local synthetic server."""
import json
from pathlib import Path
import sys

smoke = Path(sys.argv[1]).resolve()
source = smoke.read_text(encoding="utf-8").split("\ntry:\n    start(1)", 1)[0]
probe = {"__file__": str(smoke)}
exec(compile(source, str(smoke), "exec"), probe)

try:
    probe["start"](1)
    request = probe["request"]
    health = request("/health")
    request("/system/helios", status=401)
    a, pilot = probe["account"]("SnapshotAlpha", "Snapshot Pilot")
    b, wing = probe["account"]("SnapshotBeta", "Snapshot Wing")
    request(pilot, b, status=404)
    snapshot = request("/system/helios", a)["system"]
    probe["wait_for"](
        lambda: request("/system/helios", a)["system"]["julianYearsFromEpoch"]
        > snapshot["julianYearsFromEpoch"], True)
    advanced = request("/system/helios", a)["system"]["julianYearsFromEpoch"]
    p1 = request(pilot + "/chat", a)["presence"]["players"]
    p2 = request(wing + "/chat", b)["presence"]["players"]
    assert (p1, p2) == (1, 2)

    # The two successful registrations above consume two of the twelve allowed attempts.
    for _ in range(10):
        request("/auth/alpha/register", body={}, status=400)
    request("/auth/alpha/register", body={}, status=429)

    evidence = {
        "health": health, "helios": snapshot, "nextJulianYearsFromEpoch": advanced,
        "httpChecks": {"anonymousHelios": 401, "foreignCharacter": 404,
                       "invalidRegistration": 400, "thirteenthRegistration": 429},
        "presencePlayerCounts": [p1, p2],
    }
    Path(sys.argv[2]).write_text(json.dumps(evidence, indent=2) + "\n", encoding="utf-8")
finally:
    probe["stop"]()
