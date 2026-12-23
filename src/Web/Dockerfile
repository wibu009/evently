# One image recipe, three apps: build with --build-arg APP=storefront|studio|console.
# Vite bakes env vars in at build time; the values must be resolvable from the browser.
# The Console also needs --build-arg VITE_API_BASE_URL and VITE_OIDC_AUTHORITY of the staff host and realm (docker-compose.yml).
# .env files are not copied (.dockerignore), so the per-app OIDC client and LoA are set here.
FROM node:26-alpine AS source
WORKDIR /app

COPY package.json package-lock.json ./
RUN --mount=type=cache,id=evently-npm,target=/root/.npm npm ci --prefer-offline --no-audit --no-fund

COPY . .
RUN npx tsc -b

# Everything above is the same for the three apps, so it runs once. Keep the build args below it.
FROM source AS build

ARG APP=storefront
ARG VITE_API_BASE_URL=http://localhost:5000
ARG VITE_TICKETING_BASE_URL=http://localhost:5004
ARG VITE_PAYMENTS_BASE_URL=http://localhost:5006
ARG VITE_OIDC_AUTHORITY=http://localhost:18080/realms/evently
ARG VITE_STOREFRONT_URL=http://localhost:3000
ARG VITE_STUDIO_URL=http://localhost:3001
ARG VITE_CONSOLE_URL=http://localhost:3002

ENV VITE_API_BASE_URL=$VITE_API_BASE_URL \
    VITE_TICKETING_BASE_URL=$VITE_TICKETING_BASE_URL \
    VITE_PAYMENTS_BASE_URL=$VITE_PAYMENTS_BASE_URL \
    VITE_OIDC_AUTHORITY=$VITE_OIDC_AUTHORITY \
    VITE_STOREFRONT_URL=$VITE_STOREFRONT_URL \
    VITE_STUDIO_URL=$VITE_STUDIO_URL \
    VITE_CONSOLE_URL=$VITE_CONSOLE_URL

RUN case "$APP" in \
      studio)  export VITE_APP=studio VITE_OIDC_CLIENT_ID=evently-studio VITE_OIDC_ACR_VALUES=2 ;; \
      console) export VITE_APP=console VITE_OIDC_CLIENT_ID=evently-console VITE_OIDC_ACR_VALUES=2 ;; \
      *)       export VITE_APP=storefront VITE_OIDC_CLIENT_ID=evently-public-client ;; \
    esac \
    && npx vite build --mode "$APP" \
    && find "dist/$APP" -type f \( -name '*.js' -o -name '*.css' -o -name '*.svg' -o -name '*.json' \) -size +1k -exec gzip -9 -k {} +

# Serve stage: static SPA behind nginx with an index.html fallback.
FROM nginx:1.30-alpine

ARG APP=storefront
# The origins the app was built to call (the same build args as above) become the Content-Security-Policy connect-src,
# so the policy always matches the build. nginx fills ${CSP_CONNECT_SRC} into the templates when the container starts.
ARG VITE_API_BASE_URL=http://localhost:5000
ARG VITE_TICKETING_BASE_URL=http://localhost:5004
ARG VITE_PAYMENTS_BASE_URL=http://localhost:5006
ARG VITE_OIDC_AUTHORITY=http://localhost:18080/realms/evently
ENV CSP_CONNECT_SRC="'self' $VITE_API_BASE_URL $VITE_TICKETING_BASE_URL $VITE_PAYMENTS_BASE_URL $VITE_OIDC_AUTHORITY/ https://api.stripe.com"

COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY nginx/security-headers.inc.template /etc/nginx/templates/security-headers.inc.template
COPY --from=build /app/dist/${APP} /usr/share/nginx/html

EXPOSE 80
