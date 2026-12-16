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
            raise RuntimeError(f'{req.method} {path}: expected {status}, got {resp.code}, diagnostic {data[:160]!r}')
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

catalog = Path(os.environ['EG_AUDIT_SHIP_MATRIX'])
classes = json.loads(catalog.read_text(encoding='utf-8-sig'))['classes']
assert len(classes) == 18
extra = {}
for i, row in enumerate(classes):
    prefix = f'Meridian__AcquisitionNavigation__ShipyardOffers__{i}__'
    extra.update({prefix+k:v for k,v in {'OfferId':f'CHECK-{i}', 'ClassId':row['class_id'],
                  'PriceCredits':'1','InitialStock':'1','DeliveryLocationId':'NEW_EDEN_ORBIT'}.items()})

try:
    start(1, extra)
    users = [account('MatrixAlpha','Matrix Alpha'), account('MatrixBeta','Matrix Beta')]
    verified = set()
    for i, row in enumerate(classes):
        token, pilot = users[i//9]
        purchase = request(pilot+'/shipyard/purchases',token,{'requestId':str(uuid.uuid4()),'offerId':f'CHECK-{i}'})['purchase']
        docking = pilot+'/ships/'+purchase['shipId']+'/docking'
        order = request(docking, token, {'requestId':str(uuid.uuid4())})['order']
        assert order['status'] == 'RESERVED' and order['shipClass'] == row['class_id']
        state = json.loads((state_dir/'players.json').read_text(encoding='utf-8-sig'))['meridianStation']
        berth = next(berth for berth in state['berths'] if berth['id'] == order['berthId'])
        assert berth['zone'] == row['station_zone'] and berth['isDynamic'] is True
        assert request(docking+'/'+order['id']+'/cancel',token,{})['order']['status'] == 'CANCELLED'
        state = json.loads((state_dir/'players.json').read_text(encoding='utf-8-sig'))['meridianStation']
        assert not state['berths']
        verified.add(berth['zone'])
    assert len(verified) == 4
    print('PASS HTTPS docking matrix: 18 canonical classes, four correct zones, all virtual slots released', flush=True)
finally:
    stop()
