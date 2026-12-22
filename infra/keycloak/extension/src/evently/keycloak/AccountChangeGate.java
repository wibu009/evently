package evently.keycloak;

import java.util.Set;
import org.keycloak.authentication.AuthenticationFlowContext;
import org.keycloak.authentication.authenticators.browser.OTPFormAuthenticator;
import org.keycloak.authentication.authenticators.util.AcrStore;
import org.keycloak.models.Constants;
import org.keycloak.models.KeycloakSession;
import org.keycloak.models.RealmModel;
import org.keycloak.models.UserModel;
import org.keycloak.models.credential.OTPCredentialModel;

/**
 * Stands behind the identification of the user in every browser flow. The password (or a session that is already open) is
 * not enough to change how an account is secured:
 * an account with an authenticator app gives its current code, any other account confirms from its mailbox.
 */
public class AccountChangeGate extends OTPFormAuthenticator {

    private static final int SECOND_FACTOR_LEVEL = 2;

    /** Changes that would let somebody else keep the account. */
    private static final Set<String> TAKEOVER_ACTIONS = Set.of(
            "CONFIGURE_TOTP",
            "CONFIGURE_RECOVERY_AUTHN_CODES",
            "UPDATE_EMAIL",
            "webauthn-register",
            "webauthn-register-passwordless");

    /** Also need the code of an account that has one. Without one they are mailed about, see {@link AccountAlerts}. */
    private static final Set<String> SECOND_FACTOR_ACTIONS = Set.of("UPDATE_PASSWORD", "delete_credential", "delete_account");

    @Override
    public void authenticate(AuthenticationFlowContext context) {
        String action = context.getAuthenticationSession().getClientNote(Constants.KC_ACTION);
        boolean takeover = action != null && TAKEOVER_ACTIONS.contains(action);
        if (!takeover && (action == null || !SECOND_FACTOR_ACTIONS.contains(action))) {
            context.success();
            return;
        }

        if (hasAuthenticator(context.getUser())) {
            AcrStore levels = new AcrStore(context.getSession(), context.getAuthenticationSession());
            if (levels.getLevelOfAuthenticationFromCurrentAuthentication() >= SECOND_FACTOR_LEVEL) {
                context.success();
            } else {
                super.authenticate(context);
            }
        } else if (takeover) {
            MailboxConfirmation.require(context, action);
        } else {
            context.success();
        }
    }

    @Override
    public void action(AuthenticationFlowContext context) {
        if (hasAuthenticator(context.getUser())) {
            validateOTP(context);
        } else {
            authenticate(context);
        }
    }

    static boolean hasAuthenticator(UserModel user) {
        return user.credentialManager().isConfiguredFor(OTPCredentialModel.TYPE);
    }

    /** The gate decides by itself; Keycloak must not answer a missing authenticator by offering to enrol one. */
    @Override
    public boolean configuredFor(KeycloakSession session, RealmModel realm, UserModel user) {
        return true;
    }

    @Override
    public void setRequiredActions(KeycloakSession session, RealmModel realm, UserModel user) {
        // Never adds an enrolment to the account.
    }
}
