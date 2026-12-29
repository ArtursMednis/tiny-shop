# DevOps learning plan

## How it works

- **One app, all the way through.** A tiny shop. It starts as a C# Orders API, a JavaScript frontend and PostgreSQL. After Round 1 it gains a Payments service (see "The app"). The business logic stays simple; everything around it grows.
- **Five rounds.** Each round touches every area, one level deeper than the last.
- **33 sessions of about 2 hours.** Two a week is about 4 months, one a week about 8. Sessions end in a working, committed state, so a long gap does no harm.
- **Every session has the same shape:** build it, break it on purpose, fix it, then write 3-5 lines of notes in your own words.

Sessions marked ☁ use paid cloud. Everything else runs on your laptop for free.

## The app

| Part | Built with | Job |
|---|---|---|
| Frontend | JavaScript, served by nginx | Place an order, watch its status |
| Orders API | C#, PostgreSQL | Save the order, publish `OrderPlaced` |
| Payments service (from session 7) | C#, MongoDB | Call a fake, unreliable payment provider, publish `PaymentSucceeded` or `PaymentFailed` |
| Messaging (from session 7) | RabbitMQ | Carry events between the two services |

The Orders API answers "order received" straight away. The status changes from *pending* to *paid* or *failed* when the payment event comes back. Each service owns its database and never reads the other's.

## Where things run

| What | Where | Why |
|---|---|---|
| Docker, nginx, monitoring | Laptop | 6 cores and 15 GB RAM is enough |
| Everyday Kubernetes | Laptop, using k3d | Runs a small cluster inside Docker containers |
| Real Kubernetes, load balancers, TLS | DigitalOcean | Free control plane, per-second billing, simple to learn |
| CI/CD and image registry | GitHub Actions and GHCR | Free for public repositories |

Your laptop had about 6 GB of RAM free when checked, so each session starts only the containers it needs, and MongoDB gets a memory cap.

## Cost

Estimates before tax, from prices checked on 2026-12-28:

| Setup | Per hour | 3-hour session |
|---|---|---|
| One small server (1 vCPU, 2 GB) | ~$0.03 | ~$0.10 |
| Kubernetes: 2 nodes (2 vCPU, 4 GB each) + load balancer | ~$0.13 | ~$0.40 |
| The same Kubernetes setup forgotten for a full month | | ~$90 |

Expect **under $10 in total** for the cloud sessions if everything is destroyed each time. HTTPS certificates are free (Let's Encrypt). A domain name (Round 2) is an optional extra, typically around $10-15 a year; a free subdomain service also works.

### Avoiding surprise bills

We set all of this up in session 6, before creating anything larger:

1. **One command up, one command down.** All infrastructure is code (Terraform). Nothing is created by clicking.
2. **Destroy, never power off.** DigitalOcean keeps billing servers that are switched off.
3. **Nightly cleanup job.** A scheduled GitHub Action deletes everything in the lab account, even if your laptop is off. The account is used for nothing else.
4. **Check for leftovers.** Kubernetes creates load balancers and disks that Terraform does not know about. The teardown script removes and then lists them.
5. **Spend alert at $5.** This only sends an email; it is not a hard cap. That is why the nightly job matters.
6. **Protect the account.** Two-factor login, limited and expiring API tokens, and no secrets in Git. A leaked token is the likeliest route to a really large bill.

## Round 1: Hello world everywhere

*Goal: see the whole path from code to a running, monitored app.*

| # | Session | You will understand |
|---|---|---|
| 1 | Run the Orders API in Docker | Images, containers, layers, ports |
| 2 | Compose: Orders API, PostgreSQL, frontend behind nginx | Container networking, volumes, reverse proxy |
| 3 | GitHub Actions: build, test, publish image | Pipelines, artifacts, registries, tags |
| 4 | Prometheus and Grafana | Metrics, scraping, a first dashboard |
| 5 | The same app on local Kubernetes | Pods, Deployments, Services, self-healing |
| 6 ☁ | Terraform: create a server, run the app, destroy it | Infrastructure as code, SSH, cost safety net |

## Round 2: Make it deployable

*Goal: push to main, and a properly configured app with two services goes live.*

| # | Session | You will understand |
|---|---|---|
| 7 | Add the Payments service: RabbitMQ events and MongoDB | Exchanges, queues, acknowledgements, eventual consistency, database per service |
| 8 | Better images: small, cached, non-root | Multi-stage builds, health checks, graceful shutdown |
| 9 | nginx load balancing over 3 API copies | Algorithms, timeouts, retries, sticky sessions, statelessness |
| 10 ☁ | Automatic deployment to a server | Environments, approvals, secrets, rollback |
| 11 ☁ | DNS and HTTPS | Free Let's Encrypt certificates, renewal, rate limits, firewalls |
| 12 | Kubernetes configuration | ConfigMaps, Secrets, probes, CPU and memory limits |
| 13 | Structured logs with Loki, custom app metrics | Logs or metrics, labels, request rate/errors/duration |
| 14 ☁ | First managed Kubernetes cluster | Cloud load balancers, storage for two databases, self-hosted or managed |

## Round 3: Run it like production

*Goal: release under load without users noticing.*

| # | Session | You will understand |
|---|---|---|
| 15 | Package the app with Helm | Templates, per-environment values, releases |
| 16 | Traffic routing with Gateway API | Host and path routing, TLS in Kubernetes |
| 17 | Zero-downtime releases | Rolling updates, readiness, draining connections and in-flight messages |
| 18 | Database and event changes without downtime | Expand/contract, PostgreSQL migrations, mixed MongoDB documents, event versions |
| 19 | GitOps with Argo CD | Git as the source of truth, drift, rollback |
| 20 | Terraform for teams | Remote state, locking, modules, plan on pull request |
| 21 ☁ | Load testing (k6) and autoscaling | Bottlenecks, scaling on CPU and on queue length, node scaling |
| 22 | Alerting | Useful alerts, stuck orders, alert fatigue, runbooks |

## Round 4: When things go wrong

*Goal: diagnose and recover with confidence.*

| # | Session | You will understand |
|---|---|---|
| 23 | Tracing with OpenTelemetry | Following one order through both services and RabbitMQ |
| 24 | When messaging fails, plus a short RPC comparison | Outbox pattern, retries, dead-letter queues, idempotency, RPC or events |
| 25 | SLOs, error budgets and Redis caching | Deciding how reliable is reliable enough, stale data |
| 26 | Security | Image scanning, RBAC, network policies, secret management |
| 27 | Backup and restore drill for both databases | Recovery time, data loss, restoring two databases that disagree |
| 28 ☁ | Canary release with automatic rollback | Limiting the damage from a bad release |
| 29 ☁ | Incident day: I break it, you find it | Debugging method, writing a postmortem |

Incident day draws on real failure types: crash loops, out-of-memory kills, expired certificates, exhausted database connections, a growing queue nobody is reading, full disks, and bad configuration.

## Round 5: Bring it together

*Goal: prove you can do it without step-by-step help.*

| # | Session | You will understand |
|---|---|---|
| 30 ☁ | Second incident day: harder, less guidance | Diagnosing several overlapping failures |
| 31 ☁ | Supply-chain security and credential rotation | Signed images, dependency updates, rotating secrets without downtime |
| 32 ☁ | Capstone, part 1: empty account to live app | Designing it yourself, with me as reviewer |
| 33 ☁ | Capstone, part 2: load, failure, recovery | Defending your design and its trade-offs |

## Choices worth knowing about

- **ingress-nginx is not in the plan.** Many tutorials still use this Kubernetes add-on, but its maintenance was scheduled to end in March 2026. We use its recommended successor, Gateway API. nginx itself is alive and well, and you learn it in Rounds 1 and 2.
- **DigitalOcean rather than Hetzner.** Hetzner has been the usual budget choice, but it raised prices in 2026, has reported availability problems, and has no managed Kubernetes.
- **Left out on purpose:** service meshes, multi-region, running your own Kubernetes control plane, and Jenkins. All can come later if a job needs them.
- **Events rather than RPC.** With events, orders are still accepted while Payments is down. RPC over RabbitMQ makes the caller wait, so it appears only as a comparison exercise in session 24.
- **MongoDB for Payments is a learning choice.** PostgreSQL would suit payments equally well. A second kind of database is there so you learn to run, back up and monitor both. It runs as a single-node replica set, because its transactions require one.
- **AWS and Azure are postponed, not rejected.** Everything runs on DigitalOcean for now. Docker, Kubernetes, Helm and monitoring skills carry over to either one later.
- **Test certificates first.** Let's Encrypt limits how often the same certificate can be issued. Because we rebuild the environment each session, we use its staging service while practising and request real certificates only when needed.

## Progress

- [ ] Round 1 (sessions 1-6)
- [ ] Round 2 (sessions 7-14)
- [ ] Round 3 (sessions 15-22)
- [ ] Round 4 (sessions 23-29)
- [ ] Round 5 (sessions 30-33)

## Price sources

- [DigitalOcean Kubernetes](https://docs.digitalocean.com/products/kubernetes/details/pricing/), [servers](https://docs.digitalocean.com/products/droplets/details/pricing/), [load balancers](https://docs.digitalocean.com/products/networking/load-balancers/details/pricing/)
- [GitHub Actions](https://docs.github.com/en/billing/concepts/product-billing/github-actions), [GitHub Container Registry](https://docs.github.com/en/billing/concepts/product-billing/github-packages)
