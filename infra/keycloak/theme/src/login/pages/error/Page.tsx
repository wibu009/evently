/**
 * This file has been claimed for ownership from @keycloakify/login-ui version 250004.8.0.
 * To relinquish ownership and restore this file to its original content, run the following command:
 *
 * $ npx keycloakify own --path "login/pages/error/Page.tsx" --revert
 */

import { assert } from "tsafe/assert";
import { kcSanitize } from "@keycloakify/login-ui/kcSanitize";
import { useKcContext } from "../../KcContext";
import { useI18n } from "../../i18n";
import { Template } from "../../components/Template";

/**
 * Builds the RP-initiated logout URL that ends the current SSO session and returns to the app.
 *
 * The three Evently apps share one realm, so one browser holds one SSO session. Signed in to
 * Studio as an organizer, the Console gate turns that session away before any form is shown;
 * without a way to end it the visitor could never reach the staff sign-in. Logging out (with
 * Keycloak's own confirmation page, since there is no id_token_hint here) and going back to the
 * app restarts the sign-in on a clean form. The return address is only taken from the
 * redirect_uri Keycloak already validated for this client, so it cannot point anywhere else.
 */
function differentAccountUrl(realm: string, clientId: string | undefined): string | undefined {
    const { origin, pathname, search } = window.location;
    const realmsAt = pathname.indexOf("/realms/");
    if (realmsAt < 0 || !clientId) {
        return undefined;
    }

    const logout = new URL(`${origin}${pathname.slice(0, realmsAt)}/realms/${encodeURIComponent(realm)}/protocol/openid-connect/logout`);
    logout.searchParams.set("client_id", clientId);

    const redirectUri = new URLSearchParams(search).get("redirect_uri");
    if (redirectUri) {
        try {
            const parsed = new URL(redirectUri);
            if (parsed.protocol === "https:" || parsed.protocol === "http:") {
                logout.searchParams.set("post_logout_redirect_uri", `${parsed.origin}/`);
            }
        } catch {
            // Not a URL: log out without a return address; Keycloak then shows its own page.
        }
    }

    return logout.toString();
}

export function Page() {
    const { kcContext } = useKcContext();
    assert(kcContext.pageId === "error.ftl");

    const { msg } = useI18n();
    const switchAccount = differentAccountUrl(kcContext.realm.name, kcContext.client?.clientId);

    return (
        <Template displayMessage={false} headerNode={msg("errorTitle")}>
            <div id="kc-error-message">
                <p
                    className="instruction"
                    dangerouslySetInnerHTML={{ __html: kcSanitize(kcContext.message.summary) }}
                />
                {switchAccount && (
                    <p className="ev-error-actions">
                        <a id="useDifferentAccount" className="pf-v5-c-button pf-m-primary pf-m-block" href={switchAccount}>
                            {msg("evUseDifferentAccount")}
                        </a>
                    </p>
                )}
                {!kcContext.skipLink && !!kcContext.client?.baseUrl && (
                    <p>
                        <a id="backToApplication" href={kcContext.client.baseUrl}>
                            {msg("backToApplication")}
                        </a>
                    </p>
                )}
            </div>
        </Template>
    );
}
