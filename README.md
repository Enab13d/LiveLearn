
# Identity service

*init and set user-secrets*
dotnet user-secrets init --project src/services/Identity/LiveLearn.Identity.API

dotnet user-secrets set "ConnectionStrings:UsersDb" \
  "Host=localhost;Port=5432;Database=livelearn_identity;Username=YOUR_USERNAME;Password=YOUR_PASS" \
  --project src/services/Identity/LiveLearn.Identity.API

*Create migrations*
 dotnet ef migrations add InitialCreate \
    -p src/services/Identity/LiveLearn.Identity.Infrastructure \
    -s src/services/Identity/LiveLearn.Identity.API
    

# Catalog service
*init and set user-secrets*
dotnet user-secrets init --project src/services/Catalog/LiveLearn.Catalog.API

dotnet user-secrets set "ConnectionStrings:CatalogDb" \
  "Host=localhost;Port=5432;Database=livelearn_catalog;Username=YOUR_USERNAME;Password=YOUR_PASS" \
  --project src/services/Catalog/LiveLearn.Catalog.API

dotnet user-secrets set "RabbitMQ:Username" "YOUR_USERNAME" \
--project "src/services/Catalog/LiveLearn.Catalog.API"

dotnet user-secrets set "RabbitMQ:Password" "YOUR_PASS" \
--project "src/services/Catalog/LiveLearn.Catalog.API"

*Create migrations*
 dotnet ef migrations add InitialCreate \
    -p src/services/Catalog/LiveLearn.Catalog.Infrastructure \
    -c WriteDbContext \
    -s src/services/Catalog/LiveLearn.Catalog.API

# Assessment service
*init and set user-secrets*
dotnet user-secrets init --project src/services/Assessment/LiveLearn.Assessment.API

dotnet user-secrets set "ConnectionStrings:AssessmentDb" \
  "Host=localhost;Port=5432;Database=livelearn_assessment;Username=YOUR_USERNAME;Password=YOUR_PASS" \
  --project src/services/Assessment/LiveLearn.Assessment.API

dotnet user-secrets set "RabbitMQ:Username" "YOUR_USERNAME" \
--project "src/services/Assessment/LiveLearn.Assessment.API"

dotnet user-secrets set "RabbitMQ:Password" "YOUR_PASS" \
--project "src/services/Assessment/LiveLearn.Assessment.API"

*Create migrations*
 dotnet ef migrations add InitialCreate \
    -p src/services/Assessment/LiveLearn.Assessment.Infrastructure \
    -c WriteDbContext \
    -s src/services/Assessment/LiveLearn.Assessment.API

# Enrollment service
*init and set user-secrets*
dotnet user-secrets init --project src/services/Enrollment/LiveLearn.Enrollment.API

dotnet user-secrets set "ConnectionStrings:EnrollmentDb" \
  "Host=localhost;Port=5432;Database=livelearn_enrollment;Username=YOUR_USERNAME;Password=YOUR_PASS" \
  --project src/services/Enrollment/LiveLearn.Enrollment.API

dotnet user-secrets set "RabbitMQ:Username" "YOUR_USERNAME" \
--project "src/services/Enrollment/LiveLearn.Enrollment.API"

dotnet user-secrets set "RabbitMQ:Password" "YOUR_PASS" \
--project "src/services/Enrollment/LiveLearn.Enrollment.API"

*Create migrations*
 dotnet ef migrations add InitialCreate \
    -p src/services/Enrollment/LiveLearn.Enrollment.Infrastructure \
    -c WriteDbContext \
    -s src/services/Enrollment/LiveLearn.Enrollment.API

# Ordering service
*init and set user-secrets*
dotnet user-secrets init --project src/services/Ordering/LiveLearn.Ordering.API

dotnet user-secrets set "ConnectionStrings:OrderingDb" \
  "Host=localhost;Port=5432;Database=livelearn_ordering;Username=YOUR_USERNAME;Password=YOUR_PASS" \
  --project src/services/Ordering/LiveLearn.Ordering.API

dotnet user-secrets set "RabbitMQ:Username" "YOUR_USERNAME" \
--project "src/services/Ordering/LiveLearn.Ordering.API"

dotnet user-secrets set "RabbitMQ:Password" "YOUR_PASS" \
--project "src/services/Ordering/LiveLearn.Ordering.API"

*Create migrations*
 dotnet ef migrations add InitialCreate \
    -p src/services/Ordering/LiveLearn.Ordering.Infrastructure \
    -c WriteDbContext \
    -s src/services/Ordering/LiveLearn.Ordering.API

# Payment service
*init and set user-secrets*
dotnet user-secrets init --project src/services/Payment/LiveLearn.Payment.API

dotnet user-secrets set "ConnectionStrings:PaymentDb" \
  "Host=localhost;Port=5432;Database=livelearn_payment;Username=YOUR_USERNAME;Password=YOUR_PASS" \
  --project src/services/Payment/LiveLearn.Payment.API

dotnet user-secrets set "RabbitMQ:Username" "YOUR_USERNAME" \
--project "src/services/Payment/LiveLearn.Payment.API"

dotnet user-secrets set "RabbitMQ:Password" "YOUR_PASS" \
--project "src/services/Payment/LiveLearn.Payment.API"

dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." \
--project "src/services/Payment/LiveLearn.Payment.API"

*Create migrations*
 dotnet ef migrations add InitialCreate \
    -p src/services/Payment/LiveLearn.Payment.Infrastructure \
    -c WriteDbContext \
    -s src/services/Payment/LiveLearn.Payment.API

## Stripe webhooks (local)
No Dashboard destination and no ngrok needed: the Stripe CLI tunnels events to localhost.
Use a sandbox (test mode) account.

*Install and log in*
brew install stripe/stripe-cli/stripe

stripe login

*Forward events* (nginx :80 → gateway `/payment/...` → Payment `/api/webhooks/stripe`; connected accounts'
events go to `/api/webhooks/stripe-connect`, otherwise they'd reach the platform endpoint)
stripe listen \
  --events checkout.session.completed,checkout.session.expired,charge.dispute.created,refund.created,refund.updated,refund.failed,payout.paid,payout.failed \
  --forward-to http://localhost/payment/api/webhooks/stripe \
  --forward-connect-to http://localhost/payment/api/webhooks/stripe-connect

*Forward thin events* (payout onboarding, in a second terminal; the endpoint lands with US-PA04) — `stripe listen` sends snapshot and
thin events to the same `--forward-to` URL, so the thin endpoint needs its own process:
stripe listen \
  --events 'v2.core.account[requirements].updated,v2.core.account[configuration.recipient].capability_status_updated' \
  --forward-to http://localhost/payment/api/webhooks/stripe-thin

*Set the signing secret*
`stripe listen` prints `Your webhook signing secret is whsec_...` — it stays the same for this
device until you log in again, and every `stripe listen` process prints the same one. Put it into
`.env` (docker) or user-secrets (`Stripe:PlatformWebhookSecret`, `Stripe:ConnectWebhookSecret`,
`Stripe:ThinWebhookSecret` — all three required, same value):

STRIPE_SECRET_KEY=sk_test_...

STRIPE_PLATFORM_WEBHOOK_SECRET=whsec_...

STRIPE_CONNECT_WEBHOOK_SECRET=whsec_... *(same value locally)*

STRIPE_THIN_WEBHOOK_SECRET=whsec_... *(same value locally)*

*Notes*
- Events reach the service only while `stripe listen` runs.
- Stripe.net 53.1.0 pins API version `2026-10-28.endive`; snapshot events must be rendered in that
  version or parsing rejects them — set the sandbox account's API version to match.
- Test cards: `4242 4242 4242 4242` (succeeds), `4000 0000 0000 0002` (declined); any future date, any CVC.
- One-time setup: set the sandbox account's payout schedule to **manual** (in the Dashboard's payout
  settings). The balance also holds the tutors' money, so the application pays only the platform's
  commission out, after each monthly payout run.
- Trigger an event without paying: `stripe trigger checkout.session.completed`.
- A permanent destination (Dashboard / Workbench) needs a public HTTPS URL, e.g.
  `https://<ngrok-host>/payment/api/webhooks/stripe`, and has its own signing secret.

## Public HTTPS origin (ngrok)
Stripe's payout onboarding sends the tutor back to `return_url` / `refresh_url`, which must be HTTPS.
The dev compose has an opt-in `ngrok` container that tunnels a static ngrok domain to nginx, so the
whole app is reachable at `https://<NGROK_DOMAIN>` — use that origin in the browser (not
`http://localhost`) when testing payout onboarding, so the SPA's login session is on the same origin
as the return page.

*Setup*
- Sign up at ngrok, copy the authtoken and claim the free static domain (Dashboard → Domains).
- Put both into `.env`:

NGROK_AUTHTOKEN=...

NGROK_DOMAIN=<your ngrok domain> *(e.g. `<name>.ngrok-free.dev`)*

For testing only — the real domain comes with the frontend and the deployment.

*Start with the tunnel* (off by default: it makes the whole stack public)
docker compose --profile ngrok up -d

*Notes*
- Login from the ngrok origin needs it in the `livelearn-spa` Keycloak client (redirect URIs, web
  origins) — added with the frontend; until then the SPA can't sign in there.
- Request inspector: http://localhost:4040
- The free plan shows a one-time "You are about to visit…" page per browser; click through.

**Start in dev mode**
docker-compose -f docker-compose.yml -f docker-compose.override.yml up -d


