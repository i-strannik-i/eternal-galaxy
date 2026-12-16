from pathlib import Path
from datetime import datetime, timedelta, timezone
import ipaddress, json, os, re, secrets, ssl, subprocess, time, urllib.error, urllib.request, uuid
from cryptography import x509
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import rsa
from cryptography.hazmat.primitives.serialization import pkcs12
from cryptography.x509.oid import NameOID

root = Path(__file__).parent
state_dir = root / ('runtime-' + uuid.uuid4().hex)
state_dir.mkdir()
now = datetime.now(timezone.utc)
key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
name = x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, 'Eternal Galaxy isolated runtime audit')])
cert = (x509.CertificateBuilder().subject_name(name).issuer_name(name).public_key(key.public_key())
        .serial_number(x509.random_serial_number()).not_valid_before(now-timedelta(minutes=2))
        .not_valid_after(now+timedelta(days=1)).add_extension(x509.SubjectAlternativeName(
        [x509.IPAddress(ipaddress.IPv4Address('127.0.0.1'))]), False).sign(key, hashes.SHA256()))
pw = secrets.token_urlsafe(24)
pfx = state_dir / 'loopback.pfx'
pfx.write_bytes(pkcs12.serialize_key_and_certificates(b'loopback', key, cert, None,
                serialization.BestAvailableEncryption(pw.encode('ascii'))))
tls = ssl.create_default_context(cadata=cert.public_bytes(serialization.Encoding.PEM).decode('ascii'))
opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPSHandler(context=tls))
env = {k:v for k,v in os.environ.items() if not k.startswith(('ASPNETCORE_', 'DOTNET_', 'Kestrel__','Auth__','Lan__','Storage__','Meridian__','Yandex__','Alpha__'))}
env.update(ASPNETCORE_ENVIRONMENT='Production', ASPNETCORE_URLS='https://127.0.0.1:0',
           Kestrel__Certificates__Default__Path=str(pfx), Kestrel__Certificates__Default__Password=pw,
           Storage__Path=str(state_dir / 'players.json'), Auth__Stage='alpha')
proc = None
base = None
print('Isolated run: ' + state_dir.name, flush=True)

def start(index, extra=None):
    global proc, base
    log = state_dir / ('server-' + str(index) + '.log')
    with log.open('wb') as out:
        proc = subprocess.Popen([str(root/'publish'/'EternalGalaxy.Server.exe')], cwd=root/'publish',
                        env={**env, **(extra or {})}, stdout=out, stderr=subprocess.STDOUT)
    for _ in range(120):
        match = re.search(r'Now listening on:\s+(https://127\.0\.0\.1:\d+)',log.read_text(errors='replace'))
        if match:
            base = match[1]
            return
        if proc.poll() is not None:
            break
        time.sleep(.1)
    raise RuntimeError(f'server did not bind, read {log.name}')

def stop():
    global proc
    if proc is not None:
        if proc.poll() is None:
            proc.terminate()
            proc.wait(timeout=8)
        proc = None

def request(path, token=None, body=None, status=200):
    headers = {'Accept':'application/json'}
    if token: headers['Authorization'] = 'Bearer ' + token
    if body is not None: headers['Content-Type'] = 'application/json'
    req = urllib.request.Request(base + path, None if body is None else json.dumps(body).encode(), headers)
    try: resp = opener.open(req, timeout=5)
    except urllib.error.HTTPError as error: resp = error
    with resp:
        data = resp.read()
        if resp.code != status:
            raise RuntimeError(f'{req.get_method()} {path}: expected {status}, got {resp.code}, diagnostic {data[:160]!r}')
        return json.loads(data) if data else None

def account(nickname, pilot):
    token = request('/auth/alpha/register', body={'nickname':nickname,'deviceKey':secrets.token_urlsafe(32)})['token']
    a = request('/characters', token, {'name':pilot,'female':False,'complexion':0,'uniform':0,'background':0}, 201)
    return token, '/characters/' + a['id']

def wait_for(check, expected, threshold=38):
    deadline = time.monotonic() + threshold
    while time.monotonic() < deadline:
        actual = check()
        if actual == expected:
            return
        time.sleep(1)
    raise AssertionError(f'expected {expected}, observed {actual}')

import copy
manifest = {'OfferId':'CAPACITY-FIGHTER','ClassId':'FIGHTER','PriceCredits':'1',
            'InitialStock':'2','DeliveryLocationId':'NEW_EDEN_ORBIT'}
extra = {'Meridian__AcquisitionNavigation__ShipyardOffers__0__' + key: value
         for key, value in manifest.items()}
store_path = state_dir / 'players.json'

try:
    start(1, extra)
    token, pilot = account('CapacityPilot','Capacity Pilot')
    def purchase():
        return request(pilot+'/shipyard/purchases',token,{'requestId':str(uuid.uuid4()),
                                                          'offerId':'CAPACITY-FIGHTER'})['purchase']['shipId']
    def route(ship_id):
        return pilot+'/ships/'+ship_id+'/docking'
    def reserve(ship_id):
        return request(route(ship_id),token,{'requestId':str(uuid.uuid4())})['order']
    original, next_ship = purchase(), purchase()
    first = reserve(original)
    assert first['status'] == 'RESERVED'
    stop()

    data = json.loads(store_path.read_text(encoding='utf-8-sig'))
    registry = data['meridianShips']['ships']
    station = data['meridianStation']
    assert len(station['orders']) == len(station['berths']) == 1
    original_order, original_berth = station['orders'][0], station['berths'][0]
    for _ in range(999):
        ship_id, order_id, request_id = str(uuid.uuid4()), str(uuid.uuid4()), str(uuid.uuid4())
        berth_id = 'VIRTUAL-' + uuid.UUID(order_id).hex
        registry[ship_id] = dict(copy.deepcopy(registry[original]), id=ship_id, activeDockingOrderId=order_id)
        station['orders'].append(dict(original_order, id=order_id, requestId=request_id, shipId=ship_id, berthId=berth_id))
        station['berths'].append(dict(original_berth, id=berth_id, dockingOrderId=order_id))
    store_path.write_text(json.dumps(data), encoding='utf-8')
    start(2, extra)
    queued = reserve(next_ship)
    assert queued['status'] == 'QUEUED' and queued['queuePosition'] == 1 and queued['berthId'] is None
    stop()
    start(3, extra)
    saved_queue = request(route(next_ship),token)['order']
    assert saved_queue['id'] == queued['id'] and saved_queue['status'] == 'QUEUED'
    wait_for(lambda: request(route(original),token)['order']['status'], 'DOCKED', 42)
    original_path = pilot+'/ships/'+original
    departure = request(original_path+'/undocking',token,{})['order']
    assert departure['status'] == 'DEPARTING'
    wait_for(lambda: request(original_path,token)['ship']['locationId'], 'NEW_EDEN_ORBIT', 25)
    promoted = request(route(next_ship),token)['order']
    assert promoted['id'] == queued['id'] and promoted['status'] in {'RESERVED','APPROACHING','DOCKED'}
    assert promoted['berthId'] is not None
    station = json.loads(store_path.read_text(encoding='utf-8-sig'))['meridianStation']
    assert len(station['berths']) == 1000
    assert {departure['id'], promoted['id']} <= {order['id'] for order in station['orders']}
    print('PASS HTTPS capacity: 1000 active synthetic reservations, position 1 for request 1001, persists across restart, promoted after departure', flush=True)
finally:
    stop()
