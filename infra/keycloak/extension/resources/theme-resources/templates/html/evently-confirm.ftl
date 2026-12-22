<#outputformat "HTML">
<html><body>
<p><#if ["CONFIGURE_TOTP", "UPDATE_EMAIL"]?seq_contains(action)>${msg("eventlyConfirmIntro" + action)}<#else>${msg("eventlyConfirmIntroOther")}</#if></p>
<p>${msg("eventlyConfirmContinue", linkMinutes)}</p>
<p><a href="${link}">${msg("eventlyConfirmButton")}</a></p>
<p>${msg("eventlyConfirmNotYou")}</p>
</body></html>
</#outputformat>
