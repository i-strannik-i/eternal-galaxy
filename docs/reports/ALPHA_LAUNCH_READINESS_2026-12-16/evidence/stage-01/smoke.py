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

try:
    start(1)
    health = request('/health')
    assert (health['status'],health['authStage'],health['authMode']) == ('ok','alpha','nickname')
    request('/system/helios', status=401)
    a, pilot = account('AuditAlpha', 'Audit Pilot')
    b, wing = account('AuditBeta', 'Audit Copilot')
    request(pilot, b, status=404)
    system = request('/system/helios', a)['system']
    assert len(system['massiveBodies']) == 10 and len(system['stations']) == 1 and system['stations'][0]['massSolar'] == 0
    wait_for(lambda: request('/system/helios', a)['system']['julianYearsFromEpoch'] > system['julianYearsFromEpoch'],
             True, 25)
    assert request(pilot+'/chat', a)['presence']['players'] == 1
    assert request(wing+'/chat', b)['presence']['players'] == 2
    print('PASS HTTPS, alpha registration, character isolation, Helios 10 bodies + massless station, presence 1 to 2', flush=True)
    eden = pilot+'/new-eden'
    colony = request(eden,a)['state']
    for site, action in [('office','permit'),('quarry','extract'),('quarry','extract'),('refinery','refine')]:
        colony = request(eden,a,{'site':site,'action':action,'revision':colony['revision']})['state']
    assert colony['permit'] and colony['alloy'] == 1
    kern = pilot+'/kern'
    ship = request(kern+'/claim',a,{})['state']['shipId']
    assert request(kern+'/claim',a,{})['state']['shipId'] == ship
    dispatch = {'requestId':str(uuid.uuid4()),'destination':'MERIDIAN_APPROACH','cargo':True}
    transit = request(kern+'/dispatch',a,dispatch)['state']
    assert transit['cargoLocation'] == 'ONBOARD'
    assert request(kern+'/dispatch',a,dispatch)['state']['trip'] == transit['trip']
    assert request(pilot+'/shipyard/offers',a)['offers'] == []
    print('PASS early economy to alloy, idempotent starter Kern and cargo dispatch, default shipyard empty', flush=True)
    stop()
    prefix = 'Meridian__AcquisitionNavigation__ShipyardOffers__0__'
    extra = {prefix+k:v for k,v in {'OfferId':'AUDIT-FIGHTER','ClassId':'FIGHTER','PriceCredits':'1',
                                    'InitialStock':'1','DeliveryLocationId':'NEW_EDEN_ORBIT'}.items()}
    start(2,extra)
    assert request(pilot,a)['name'] == 'Audit Pilot'
    assert request(eden,a)['state']['alloy'] == 1
    wait_for(lambda: request(kern,a)['state']['trip']['status'], 'ARRIVED')
    landed = request(kern,a)['state']
    assert landed['deliveries'] == 1 and landed['cargoLocation'] == 'MERIDIAN_APPROACH'
    print('PASS after restart: session, character, alloy and current trip restored; cargo delivered exactly once', flush=True)
    assert request(pilot+'/shipyard/offers',a)['offers'][0]['offerId'] == 'AUDIT-FIGHTER'
    synthetic = request(pilot+'/shipyard/purchases',a,{'requestId':str(uuid.uuid4()),'offerId':'AUDIT-FIGHTER'})['purchase']
    fighter = pilot+'/ships/'+synthetic['shipId']
    docking = fighter+'/docking'
    reserved = request(docking,a,{'requestId':str(uuid.uuid4())})['order']
    assert reserved['status'] == 'RESERVED'
    assert request(docking+'/'+reserved['id']+'/cancel',a,{})['order']['status'] == 'CANCELLED'
    request(docking, b, {'requestId':str(uuid.uuid4())}, 404)
    request(docking, a, {'requestId':str(uuid.UUID(int=0))}, 400)
    active_request = {'requestId':str(uuid.uuid4())}
    active = request(docking,a,active_request)['order']
    assert request(docking,a,active_request)['order']['id'] == active['id']
    assert active['status'] == 'RESERVED' and active['id'] != reserved['id']
    stop()
    start(3,extra)
    assert request(docking,a)['order']['id'] == active['id']
    wait_for(lambda: request(docking,a)['order']['status'], 'DOCKED', 42)
    assert request(fighter,a)['ship']['locationId'] == 'MERIDIAN'
    assert request(pilot+'/meridian/overview',a)['overview']['ships']
    assert request(fighter+'/undocking',a,{})['order']['status'] == 'DEPARTING'
    wait_for(lambda: request(fighter,a)['ship']['locationId'], 'NEW_EDEN_ORBIT', 25)
    print('PASS synthetic fighter: owner and empty request checks, idempotent reservation, cancellation, restart, docking, EGO overview and departure', flush=True)
finally:
    stop()
