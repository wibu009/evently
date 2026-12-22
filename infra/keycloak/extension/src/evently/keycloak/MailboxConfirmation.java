package evently.keycloak;

import jakarta.ws.rs.core.Response;
import jakarta.ws.rs.core.UriBuilder;
import java.net.URI;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import org.jboss.logging.Logger;
import org.keycloak.authentication.AuthenticationFlowContext;
import org.keycloak.authentication.AuthenticationFlowError;
import org.keycloak.authentication.actiontoken.execactions.ExecuteActionsActionToken;
import org.keycloak.common.util.Time;
import org.keycloak.email.EmailException;
import org.keycloak.email.EmailTemplateProvider;
import org.keycloak.models.KeycloakSession;
import org.keycloak.models.SingleUseObjectProvider;
import org.keycloak.models.UserModel;
import org.keycloak.protocol.oidc.utils.RedirectUtils;
import org.keycloak.services.resources.LoginActionsService;
import org.keycloak.sessions.AuthenticationSessionModel;

/**
 * Lets an account change continue only from the mailbox of the account: the action runs behind a one-time link sent there.
 * A link and not a code, because a code can be talked out of somebody on a fake page or on the phone.
 */
final class MailboxConfirmation {

    private static final Logger LOG = Logger.getLogger(MailboxConfirmation.class);
    private static final int LINK_LIFETIME_SECONDS = 15 * 60;
    private static final int RESEND_AFTER_SECONDS = 60;

    private MailboxConfirmation() {
    }

    static void require(AuthenticationFlowContext context, String action) {
        UserModel user = context.getUser();
        if (user.getEmail() == null || user.getEmail().isBlank()) {
            fail(context, "eventlyConfirmNoEmail");
            return;
        }

        if (maySend(context.getSession(), user, action)) {
            try {
                send(context, user, action);
            } catch (EmailException e) {
                LOG.error("Could not send the confirmation link", e);
                fail(context, "emailSendErrorMessage");
                return;
            }
        }

        context.challenge(context.form().setInfo("eventlyConfirmSent").createInfoPage());
    }

    /** One mail per account, action and minute, so that reloading the page does not flood the mailbox. */
    private static boolean maySend(KeycloakSession session, UserModel user, String action) {
        SingleUseObjectProvider store = session.getProvider(SingleUseObjectProvider.class);
        return store.putIfAbsent("evently-confirm:" + action + ":" + user.getId(), RESEND_AFTER_SECONDS);
    }

    private static void send(AuthenticationFlowContext context, UserModel user, String action) throws EmailException {
        KeycloakSession session = context.getSession();
        AuthenticationSessionModel authSession = context.getAuthenticationSession();
        ExecuteActionsActionToken token = new ExecuteActionsActionToken(
                user.getId(),
                user.getEmail(),
                Time.currentTime() + LINK_LIFETIME_SECONDS,
                List.of(action),
                returnUri(session, authSession),
                authSession.getClient().getClientId());
        UriBuilder link = LoginActionsService.actionTokenProcessor(context.getUriInfo())
                .queryParam("key", token.serialize(session, context.getRealm(), context.getUriInfo()));

        Map<String, Object> attributes = new HashMap<>();
        attributes.put("link", link.build(context.getRealm().getName()).toString());
        attributes.put("linkMinutes", LINK_LIFETIME_SECONDS / 60);
        attributes.put("action", action);

        session.getProvider(EmailTemplateProvider.class)
                .setAuthenticationSession(authSession)
                .setRealm(context.getRealm())
                .setUser(user)
                .send("eventlyConfirmSubject", "evently-confirm.ftl", attributes);
    }

    /** The home page of the app the person came from: its sign-in callback cannot be opened on its own. */
    private static String returnUri(KeycloakSession session, AuthenticationSessionModel authSession) {
        String requested = authSession.getRedirectUri();
        if (requested == null) {
            return null;
        }

        URI uri = URI.create(requested);
        String home = uri.getScheme() + "://" + uri.getRawAuthority() + "/";
        return RedirectUtils.verifyRedirectUri(session, home, authSession.getClient());
    }

    private static void fail(AuthenticationFlowContext context, String message) {
        Response page = context.form().setError(message).createErrorPage(Response.Status.BAD_REQUEST);
        context.failure(AuthenticationFlowError.INTERNAL_ERROR, page);
    }
}
