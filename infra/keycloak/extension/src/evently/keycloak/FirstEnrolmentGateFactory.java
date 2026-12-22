package evently.keycloak;

public class FirstEnrolmentGateFactory extends GateFactory {

    public FirstEnrolmentGateFactory() {
        super("evently-first-enrolment-gate", "Evently first enrolment gate",
                "The first authenticator app is enrolled only from a link sent to the mailbox of the account.",
                new FirstEnrolmentGate());
    }
}
