package evently.keycloak;

import java.util.HashMap;
import java.util.Map;
import org.jboss.logging.Logger;
import org.keycloak.email.EmailException;
import org.keycloak.email.EmailTemplateProvider;
import org.keycloak.events.Details;
import org.keycloak.events.Event;
import org.keycloak.events.EventListenerProvider;
import org.keycloak.events.EventListenerTransaction;
import org.keycloak.events.EventType;
import org.keycloak.events.admin.AdminEvent;
import org.keycloak.http.HttpRequest;
import org.keycloak.models.KeycloakSession;
import org.keycloak.models.RealmModel;
import org.keycloak.models.UserModel;
import org.keycloak.models.utils.KeycloakModelUtils;
import org.keycloak.models.utils.UserModelDelegate;

/** Mails the owner when the password, an authenticator or the email address of an account changed. */
public class AccountAlerts implements EventListenerProvider {

    private static final Logger LOG = Logger.getLogger(AccountAlerts.class);

    private final KeycloakSession session;
    private final EventListenerTransaction afterCommit = new EventListenerTransaction(null, this::send);

    AccountAlerts(KeycloakSession session) {
        this.session = session;
        session.getTransactionManager().enlistAfterCompletion(afterCommit);
    }

    @Override
    public void onEvent(Event event) {
        if (event.getError() == null && event.getRealmId() != null && event.getUserId() != null && kind(event) != null) {
            afterCommit.addEvent(event.clone());
        }
    }

    @Override
    public void onEvent(AdminEvent event, boolean includeRepresentation) {
        // Changes made by the services of Evently are mailed by those services.
    }

    /** Which text to send; null for everything that is not a change of how the account is secured. */
    private static String kind(Event event) {
        if (event.getType() == EventType.UPDATE_EMAIL) {
            return "email";
        }

        boolean password = event.getDetails() != null && "password".equals(event.getDetails().get(Details.CREDENTIAL_TYPE));
        if (event.getType() == EventType.UPDATE_CREDENTIAL) {
            return password ? "password" : "added";
        }

        return event.getType() == EventType.REMOVE_CREDENTIAL ? "removed" : null;
    }

    private void send(Event event) {
        HttpRequest request = session.getContext().getHttpRequest();
        KeycloakModelUtils.runJobInTransaction(session.getKeycloakSessionFactory(), job -> {
            RealmModel realm = job.realms().getRealm(event.getRealmId());
            job.getContext().setRealm(realm);
            job.getContext().setHttpRequest(request);
            UserModel user = job.users().getUserById(realm, event.getUserId());
            if (user == null) {
                return;
            }

            String kind = kind(event);
            if (user.getEmail() != null) {
                send(job, realm, user, kind);
            }

            // The old address is the one a thief cannot read.
            String previous = event.getDetails() == null ? null : event.getDetails().get(Details.PREVIOUS_EMAIL);
            if ("email".equals(kind) && previous != null && !previous.equalsIgnoreCase(user.getEmail())) {
                send(job, realm, new UserModelDelegate(user) {
                    @Override
                    public String getEmail() {
                        return previous;
                    }
                }, kind);
            }
        });
    }

    private static void send(KeycloakSession session, RealmModel realm, UserModel user, String kind) {
        Map<String, Object> attributes = new HashMap<>();
        attributes.put("kind", kind);
        try {
            session.getProvider(EmailTemplateProvider.class)
                    .setRealm(realm)
                    .setUser(user)
                    .send("eventlyAlertSubject", "evently-alert.ftl", attributes);
        } catch (EmailException e) {
            LOG.error("Could not send an account alert", e);
        }
    }

    @Override
    public void close() {
    }
}
