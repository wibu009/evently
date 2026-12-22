"""
Generates the two realms of Evently from one script.

    python infra/keycloak/scripts/configure_apps.py

  * evently        infra/keycloak/realm/evently-realm-export.json        the marketplace: fans and organizers (edited in place)
  * evently-staff  infra/keycloak/realm/evently-staff-realm-export.json  Evently staff, and nobody else (rewritten completely)

`--import-realm` creates a realm that does not exist yet and never overwrites an existing one. So a new stack gets both, an
existing stack gets `evently-staff` on its next start, and changes to a realm that is already there need a reset or a change
by hand in Keycloak.

Apps (see docs/marketplace-plan.md and docs/console-isolation.md):
  * Storefront  evently        evently-public-client  LoA 1 password, LoA 2 OTP on demand (step-up)
  * Studio      evently        evently-studio         LoA 2 (OTP) on every sign-in
  * Profile     evently        account-console        LoA 1, and LoA 2 for changes to the account; the default of the realm
  * Console     evently-staff  evently-console        LoA 2, short sessions, own audience; the only client of that realm

The realms share no account, session, signing key or client. The staff gate runs AFTER the user is identified by either the
SSO cookie or the forms, so an existing SSO session cannot be used to slip into the wrong app.
"""
import copy
import json
import pathlib
import re
import uuid

REALM_FILE = pathlib.Path(__file__).resolve().parents[1] / 'realm' / 'evently-realm-export.json'
# Fixed namespace: ids stay stable across runs, so re-running the script produces no diff.
NS = uuid.UUID('6f1c6c34-1d0f-4d8e-9a1e-000000000001')
STAFF_REALM_FILE = REALM_FILE.with_name('evently-staff-realm-export.json')
STAFF_REALM = 'evently-staff'
STAFF_ROLE = 'administrator'
# Only tokens carrying this audience are accepted by the Console API.
STAFF_AUDIENCE = 'evently-console-api'
# Providers of infra/keycloak/providers/evently-keycloak-extension.jar. Without the jar nobody can sign in: it fails closed.
CHANGE_GATE = 'evently-account-change-gate'
ENROLMENT_GATE = 'evently-first-enrolment-gate'
ACCOUNT_ALERTS = 'evently-account-alerts'
RECOVERY_FLOW = 'Account recovery'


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


def app_flows(app, staff_only, loa2_max_age):
    """
    Top level: identify (cookie | forms) REQUIRED, then the staff gate CONDITIONAL. The marketplace adds the two gates of
    infra/keycloak/extension: a password alone neither enrols an authenticator nor changes how an account is secured.
    """
    p = app.lower()
    forms_execs = [execution(10, 'CONDITIONAL', flow_alias=f'{p} level 1')]
    forms_execs.append(execution(20, 'CONDITIONAL', flow_alias=f'{p} level 2'))
    flows = [
        flow(f'{app} browser', f'{app} sign-in.', [
            execution(10, 'REQUIRED', flow_alias=f'{p} identify'),
            execution(20, 'CONDITIONAL', flow_alias=f'{p} staff gate'),
        ] + ([] if staff_only else [execution(30, 'REQUIRED', authenticator=CHANGE_GATE)]), top_level=True),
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
        ] + ([] if staff_only else [execution(15, 'REQUIRED', authenticator=ENROLMENT_GATE)]) + [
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


def recovery_flows():
    """
    Forgotten password. Keycloak's own flow also replaces the authenticator from the link in the email, so whoever reads the
    mailbox of an organizer would get past the second factor. Here an account with an authenticator gives its current code.
    """
    return [
        flow(RECOVERY_FLOW, 'Forgotten password: a link to the mailbox, and the code of an account that has one.', [
            execution(10, 'REQUIRED', authenticator='reset-credentials-choose-user'),
            execution(20, 'REQUIRED', authenticator='reset-credential-email'),
            execution(30, 'CONDITIONAL', flow_alias=f'{RECOVERY_FLOW} second factor'),
            execution(40, 'REQUIRED', authenticator='reset-password'),
        ], top_level=True),
        flow(f'{RECOVERY_FLOW} second factor', 'Only for accounts with an authenticator.', [
            execution(10, 'REQUIRED', authenticator='conditional-user-configured'),
            execution(20, 'REQUIRED', authenticator='auth-otp-form'),
        ]),
    ]


def required_action(alias, name, priority):
    return {'alias': alias, 'name': name, 'providerId': alias, 'enabled': True, 'defaultAction': False, 'priority': priority,
            'config': {}}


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


def with_own_ids(realm):
    """
    Ids are unique across realms in Keycloak's database. Every id is replaced, also those built in this script: an existing
    marketplace realm still holds the flows of the time when the Console belonged to it, under the ids `uid` gives them, and
    Keycloak does not start when an import collides with them.
    """
    return json.loads(re.sub(
        r'[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}', lambda m: uid(f'{STAFF_REALM}:{m.group(0)}'), json.dumps(realm)))


def staff_realm(marketplace):
    """The staff realm: Keycloak's own flows and scopes taken from the marketplace export under new ids, and one client."""
    text = json.dumps(marketplace)
    text = text.replace('default-roles-evently', f'default-roles-{STAFF_REALM}')
    text = text.replace('/realms/evently/', f'/realms/{STAFF_REALM}/').replace('/admin/evently/', f'/admin/{STAFF_REALM}/')
    realm = json.loads(text)

    apps = ('storefront', 'studio', 'profile', 'Storefront', 'Studio', 'Profile')
    flows, configs = app_flows('Console', staff_only=True, loa2_max_age=900)
    realm['authenticationFlows'] = [f for f in realm['authenticationFlows'] if not f['alias'].startswith(apps)] + flows
    realm['authenticatorConfig'] = [c for c in realm['authenticatorConfig'] if not c['alias'].startswith(apps)] + configs

    own = ('evently-public-client', 'evently-studio', 'evently-confidential-client')
    realm['clients'] = [c for c in realm['clients'] if c['clientId'] not in own]
    for client in realm['clients']:
        # No self-service pages: they would accept a password alone, and enrolling a new authenticator there would undo the
        # second factor. No password grant and no realm-local admin console either.
        if client['clientId'] in ('account', 'account-console', 'admin-cli', 'security-admin-console'):
            client['enabled'] = False
    for name in own:
        realm['roles'].get('client', {}).pop(name, None)
        realm.get('clientScopeMappings', {}).pop(name, None)

    console = spa_client(
        'evently-console', 'Evently Console', 'Evently staff only. Authorization Code + PKCE, LoA 2, short sessions.',
        [5175, 3002], flows[0]['id'], always_second_factor=True, session_idle=900, session_max=14400)
    console['id'] = uid('staff:client:evently-console')
    console['fullScopeAllowed'] = False
    console['protocolMappers'] = [{
        'id': uid('staff:mapper:console-audience'),
        'name': 'console-api-audience',
        'protocol': 'openid-connect',
        'protocolMapper': 'oidc-audience-mapper',
        'consentRequired': False,
        'config': {
            'included.custom.audience': STAFF_AUDIENCE,
            'access.token.claim': 'true',
            'id.token.claim': 'false',
            'introspection.token.claim': 'true',
        },
    }]
    realm['clients'].append(console)
    realm.setdefault('scopeMappings', []).append({'client': 'evently-console', 'roles': [STAFF_ROLE]})

    realm.update({
        'realm': STAFF_REALM,
        'displayName': 'Evently staff',
        'users': [],
        'groups': [],
        'identityProviders': [],
        'identityProviderMappers': [],
        'browserFlow': flows[0]['alias'],
        # Accounts are created by an operator in Keycloak. Nothing here creates or recovers one from the outside.
        'registrationAllowed': False,
        'resetPasswordAllowed': False,
        'rememberMe': False,
        'ssoSessionIdleTimeout': 900,
        'ssoSessionMaxLifespan': 14400,
        'accessTokenLifespan': 300,
        # Sign-ins and changes of staff accounts stay traceable for 90 days.
        'eventsEnabled': True,
        'eventsExpiration': 90 * 24 * 3600,
        'adminEventsEnabled': True,
        'adminEventsDetailsEnabled': True,
    })
    return realm


def main():
    realm = json.loads(REALM_FILE.read_text(encoding='utf-8'))

    apps = {
        'Storefront': dict(staff_only=False, loa2_max_age=900),
        'Studio': dict(staff_only=False, loa2_max_age=3600),
        'Profile': dict(staff_only=False, loa2_max_age=900),
    }
    retired_prefixes = ('backstage', 'storefront', 'studio', 'console', 'profile', 'Storefront', 'Studio', 'Console', 'Profile',
                        RECOVERY_FLOW)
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
    realm['clients'] = clients

    # The account pages, and any client without a flow of its own, get the flow that protects account changes. Keycloak's own
    # default asks for the password only, also from somebody who has an authenticator.
    realm['browserFlow'] = 'Profile browser'
    realm['authenticationFlows'].extend(recovery_flows())
    realm['resetCredentialsFlow'] = RECOVERY_FLOW
    realm['eventsListeners'] = ['jboss-logging', ACCOUNT_ALERTS]
    # UPDATE_EMAIL makes the address read-only everywhere else, so it changes only through the gate and a link to the new one.
    realm['requiredActions'] = [a for a in realm['requiredActions'] if a['alias'] not in ('UPDATE_EMAIL', 'delete_credential')] + [
        required_action('UPDATE_EMAIL', 'Update Email', 1010), required_action('delete_credential', 'Delete Credential', 1020)]

    # Email ownership is proven by Keycloak (ticket transfers and organization invitations rely on
    # `email_verified`). Development mail goes to Mailpit; production overrides smtpServer.
    realm['verifyEmail'] = True
    realm['smtpServer'] = {
        'host': 'evently.mailpit',
        'port': '1025',
        'from': 'no-reply@evently.local',
        'fromDisplayName': 'Evently',
        'auth': 'false',
        'ssl': 'false',
        'starttls': 'false',
    }

    REALM_FILE.write_text(json.dumps(realm, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    STAFF_REALM_FILE.write_text(json.dumps(with_own_ids(staff_realm(copy.deepcopy(realm))), indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    print('realms updated:', ', '.join(f'{a} -> {i}' for a, i in flow_ids.items()))


if __name__ == '__main__':
    main()
