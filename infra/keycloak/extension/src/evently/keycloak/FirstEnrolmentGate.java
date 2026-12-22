package evently.keycloak;

import org.keycloak.authentication.AuthenticationFlowContext;
import org.keycloak.authentication.Authenticator;
import org.keycloak.models.KeycloakSession;
import org.keycloak.models.RealmModel;
import org.keycloak.models.UserModel;

/**
 * Stands in front of the one-time code. Keycloak would let an account that has no authenticator yet enrol one right after the
 * password; here the first enrolment has to come from the mailbox of the account.
 */
public class FirstEnrolmentGate implements Authenticator {

    @Override
    public void authenticate(AuthenticationFlowContext context) {
        if (AccountChangeGate.hasAuthenticator(context.getUser())) {
            context.success();
        } else {
            MailboxConfirmation.require(context, UserModel.RequiredAction.CONFIGURE_TOTP.name());
        }
    }

    @Override
    public void action(AuthenticationFlowContext context) {
        authenticate(context);
    }

    @Override
    public boolean requiresUser() {
        return true;
    }

    @Override
    public boolean configuredFor(KeycloakSession session, RealmModel realm, UserModel user) {
        return true;
    }

    @Override
    public void setRequiredActions(KeycloakSession session, RealmModel realm, UserModel user) {
        // Never adds an enrolment to the account.
    }

    @Override
    public void close() {
    }
}
