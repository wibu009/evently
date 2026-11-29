"""
Rewrites the three front-door clients of the `evently` realm export and their browser flows.

    python tools/keycloak/configure_apps.py            # edits .files/evently-realm-export.json in place

Run it whenever the app split changes, then reset the Keycloak data volume so `--import-realm`
re-imports (import never overwrites an existing realm).

Apps (see docs/marketplace-plan.md):
  * Storefront  evently-public-client  anyone except Evently staff; LoA 1 password, LoA 2 OTP on demand (step-up)
  * Studio      evently-studio         anyone except Evently staff; LoA 2 (OTP) on every sign-in
  * Console     evently-console        Evently staff only (realm role `administrator`); LoA 2, short sessions

The staff gate runs AFTER the user is identified by either the SSO cookie or the forms, so an existing
SSO session cannot be used to slip into the wrong app.
"""
import json
import pathlib
import uuid

REALM_FILE = pathlib.Path(__file__).resolve().parents[2] / '.files' / 'evently-realm-export.json'
# Fixed namespace: ids stay stable across runs, so re-running the script produces no diff.
NS = uuid.UUID('6f1c6c34-1d0f-4d8e-9a1e-000000000001')
STAFF_ROLE = 'administrator'


def uid(name: str) -> str:
    return str(uuid.uuid5(NS, name))


def execution(priority, requirement, authenticator=None, flow_alias=None, config=None):
    e = {
        'requirement': requirement,
        'priority': priority,
        'userSetupAllowed': False,
        'authenticatorFlow': flow_alias is not None,
        'autheticatorFlow': flow_alias is not None,  # Keycloak's own (misspelled) export key
    }
    if authenticator:
        e['authenticator'] = authenticator
    if flow_alias:
        e['flowAlias'] = flow_alias
    if config:
        e['authenticatorConfig'] = config
    return e


def flow(alias, description, executions, top_level=False):
    return {
        'id': uid('flow:' + alias),
        'alias': alias,
        'description': description,
        'providerId': 'basic-flow',
        'topLevel': top_level,
        'builtIn': False,
        'authenticationExecutions': executions,
    }


def config(alias, values):
    return {'id': uid('config:' + alias), 'alias': alias, 'config': values}


def app_flows(app, always_second_factor, staff_only, loa2_max_age):
    """Top level: identify (cookie | forms) REQUIRED, then the staff gate CONDITIONAL."""
    p = app.lower()
    forms_execs = [execution(10, 'CONDITIONAL', flow_alias=f'{p} level 1')]
    forms_execs.append(execution(20, 'CONDITIONAL', flow_alias=f'{p} level 2'))
    flows = [
        flow(f'{app} browser', f'{app} sign-in.', [
            execution(10, 'REQUIRED', flow_alias=f'{p} identify'),
            execution(20, 'CONDITIONAL', flow_alias=f'{p} staff gate'),
        ], top_level=True),
        flow(f'{p} identify', 'SSO cookie, or the sign-in forms.', [
            execution(10, 'ALTERNATIVE', authenticator='auth-cookie'),
            execution(20, 'ALTERNATIVE', flow_alias=f'{p} forms'),
        ]),
        flow(f'{p} forms', 'Password, then a second factor when the client or the request asks for LoA 2.', forms_execs),
        flow(f'{p} level 1', 'LoA 1 - password.', [
            execution(10, 'REQUIRED', authenticator='conditional-level-of-authentication', config=f'{p}-loa1'),
            execution(20, 'REQUIRED', authenticator='auth-username-password-form'),
        ]),
        flow(f'{p} level 2', 'LoA 2 - one-time code (enrolment is forced the first time it is needed).', [
            execution(10, 'REQUIRED', authenticator='conditional-level-of-authentication', config=f'{p}-loa2'),
            execution(20, 'REQUIRED', authenticator='auth-otp-form'),
        ]),
        flow(f'{p} staff gate',
             'Evently staff only.' if staff_only else 'Evently staff accounts are turned away here (they use the Console).', [
                 execution(10, 'REQUIRED', authenticator='conditional-user-role', config=f'{p}-gate-role'),
                 execution(20, 'REQUIRED', authenticator='deny-access-authenticator', config=f'{p}-gate-deny'),
             ]),
    ]
    configs = [
        config(f'{p}-loa1', {'loa-condition-level': '1', 'loa-max-age': '36000'}),
        config(f'{p}-loa2', {'loa-condition-level': '2', 'loa-max-age': str(loa2_max_age)}),
        # negate=true -> the gate fires for users WITHOUT the staff role (Console); false -> for staff (others)
        config(f'{p}-gate-role', {'condUserRole': STAFF_ROLE, 'negate': 'true' if staff_only else 'false'}),
        config(f'{p}-gate-deny', {'denyErrorMessage':
                                  'This sign-in is for Evently staff.' if staff_only
                                  else 'Evently staff accounts cannot sign in here. Use the Console.'}),
    ]
    return flows, configs


def spa_client(client_id, name, description, ports, flow_id, always_second_factor, session_idle, session_max, base=None):
    origins = [f'http://localhost:{port}' for port in ports]
    attributes = {
        'pkce.code.challenge.method': 'S256',
        'post.logout.redirect.uris': '##'.join(o + '/' for o in origins),
        'acr.loa.map': json.dumps({'1': '1', '2': '2'}),
        'oauth2.device.authorization.grant.enabled': 'false',
        'oidc.ciba.grant.enabled': 'false',
        'backchannel.logout.session.required': 'true',
        'display.on.consent.screen': 'false',
        'access.token.lifespan': '300',
        'client.session.idle.timeout': str(session_idle),
        'client.session.max.lifespan': str(session_max),
    }
    if always_second_factor:
        attributes['default.acr.values'] = '2'
        attributes['minimum.acr.value'] = '2'
    client = dict(base or {})
    client.update({
        'clientId': client_id,
        'name': name,
        'description': description,
        'enabled': True,
        'publicClient': True,
        'protocol': 'openid-connect',
        'standardFlowEnabled': True,
        'implicitFlowEnabled': False,
        'directAccessGrantsEnabled': False,
        'serviceAccountsEnabled': False,
        'frontchannelLogout': True,
        'consentRequired': False,
        'fullScopeAllowed': True,
        'redirectUris': [o + '/*' for o in origins],
        'webOrigins': origins,
        'attributes': {**(client.get('attributes') or {}), **attributes},
        'authenticationFlowBindingOverrides': {'browser': flow_id},
        'defaultClientScopes': ['web-origins', 'acr', 'roles', 'profile', 'email'],
    })
    client.setdefault('id', uid('client:' + client_id))
    client.setdefault('optionalClientScopes', [])
    return client


def main():
    realm = json.loads(REALM_FILE.read_text(encoding='utf-8'))

    apps = {
        'Storefront': dict(always_second_factor=False, staff_only=False, loa2_max_age=900),
        'Studio': dict(always_second_factor=True, staff_only=False, loa2_max_age=3600),
        'Console': dict(always_second_factor=True, staff_only=True, loa2_max_age=900),
    }
    retired_prefixes = ('backstage', 'storefront', 'studio', 'console', 'Storefront', 'Studio', 'Console')
    realm['authenticationFlows'] = [f for f in realm['authenticationFlows'] if not f['alias'].startswith(retired_prefixes)]
    realm['authenticatorConfig'] = [c for c in realm.get('authenticatorConfig', []) if not c['alias'].startswith(retired_prefixes)]

    flow_ids = {}
    for app, options in apps.items():
        flows, configs = app_flows(app, **options)
        realm['authenticationFlows'].extend(flows)
        realm['authenticatorConfig'].extend(configs)
        flow_ids[app] = flows[0]['id']

    clients = [c for c in realm['clients'] if c['clientId'] not in ('evently-backstage', 'evently-studio', 'evently-console')]
    storefront = next(c for c in clients if c['clientId'] == 'evently-public-client')
    clients[clients.index(storefront)] = spa_client(
        'evently-public-client', 'Evently Storefront', 'Ticket buyers. Authorization Code + PKCE; staff denied.',
        [5173, 3000], flow_ids['Storefront'], always_second_factor=False, session_idle=86400, session_max=2592000,
        base=storefront)
    clients.append(spa_client(
        'evently-studio', 'Evently Studio', 'Organizers run their own events. Authorization Code + PKCE, LoA 2; staff denied.',
        [5174, 3001], flow_ids['Studio'], always_second_factor=True, session_idle=1800, session_max=28800))
    clients.append(spa_client(
        'evently-console', 'Evently Console', 'Evently staff only. Authorization Code + PKCE, LoA 2, short sessions.',
        [5175, 3002], flow_ids['Console'], always_second_factor=True, session_idle=900, session_max=14400))
    realm['clients'] = clients

    # Email ownership is proven by Keycloak (ticket transfers and organization invitations rely on
    # `email_verified`). Development mail goes to Mailpit; production overrides smtpServer.
    realm['verifyEmail'] = True
    realm['smtpServer'] = {
        'host': 'mailpit',
        'port': '1025',
        'from': 'no-reply@evently.local',
        'fromDisplayName': 'Evently',
        'auth': 'false',
        'ssl': 'false',
        'starttls': 'false',
    }

    REALM_FILE.write_text(json.dumps(realm, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    print('realm updated:', ', '.join(f'{a} -> {i}' for a, i in flow_ids.items()))


if __name__ == '__main__':
    main()
