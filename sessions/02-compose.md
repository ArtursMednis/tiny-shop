# Session 2: Compose, PostgreSQL and nginx

Run every command from the repository root, in PowerShell.

## The ideas

```
browser --> web (nginx) --+--> static files
            port 8080     |
                          +--> /api/... --> orders-api --> db (PostgreSQL) --> volume
```

- **Compose** describes several containers in one file and starts them together. It replaces the long `docker run` commands from session 1.
- **Service names are host names.** Compose puts the containers on a private network where `db` and `orders-api` are real addresses.
- **A reverse proxy** receives every request and passes it to the right place. Here nginx serves the frontend and forwards `/api/` to the Orders API.
- **A volume** is storage that lives outside any container.

Read these first, in this order:

1. [compose.yaml](../compose.yaml): the three services
2. [nginx.conf](../src/web/nginx.conf): the two routing rules
3. [Program.cs](../src/orders-api/Program.cs): the same API, now using PostgreSQL

**Look for:** which of the three services can you reach from your laptop?

## Part 1: Start everything

The database password comes from a `.env` file that Git ignores. Create yours from the example:

```powershell
Copy-Item .env.example .env
```

```powershell
docker compose up -d --build
```

```powershell
docker compose ps
```

Open http://localhost:8080 and place a few orders.

## Part 2: Look inside

Ask nginx's container where `orders-api` is:

```powershell
docker compose exec web getent hosts orders-api
```

See your orders in the database itself:

```powershell
docker compose exec db psql -U orders -c "SELECT product, quantity, status FROM orders"
```

Follow the logs of all three services at once, place an order, and watch it pass through. Press Ctrl+C to stop:

```powershell
docker compose logs -f
```

## Part 3: Break it

Predict the result before running each one.

### A. Do the orders survive?

`down` removes all three containers:

```powershell
docker compose down
```

```powershell
docker compose up -d
```

Reload the page. Where were the orders in between? (`docker volume ls`)

### B. The wrong database address

In `compose.yaml`, change `Host=db` to `Host=localhost`, then:

```powershell
docker compose up -d
```

```powershell
docker compose ps -a
```

```powershell
docker compose logs orders-api
```

Explain the error using what you learned in session 1. Then change it back and run `docker compose up -d` again.

### C. The database goes away

```powershell
docker compose stop db
```

Reload the page. What does the user see? Then start it again and reload. Did the API need a restart?

```powershell
docker compose start db
```

### D. The API goes away

```powershell
docker compose stop orders-api
```

Reload the page and **wait at least a minute**. Two questions:

1. Why does the page itself still load?
2. Why does the error take so long, and why is that dangerous on a busy site?

Now fix the waiting. In `src/web/nginx.conf`, add this line under `proxy_pass`:

```nginx
proxy_connect_timeout 2s;
```

The configuration is baked into the image, so rebuild. This also starts the API again:

```powershell
docker compose up -d --build
```

Stop the API once more, reload the page and compare:

```powershell
docker compose stop orders-api
```

## Part 4: Clean up

This stops everything and keeps your orders:

```powershell
docker compose down
```

Adding `-v` also deletes the volume, **and every order in it**. Try it once now, while the data is worthless:

```powershell
docker compose down -v
```

Write your notes below, then commit:

```powershell
git add .
```

```powershell
git commit -m "Session 2: Compose, PostgreSQL and nginx"
```

## If something goes wrong

- **502 or 504 after recreating the API:** nginx looks up the address of `orders-api` once, when it starts. If the new container got a different address, run `docker compose restart web`. We fix this properly in session 9.
- **The web container exits with "host not found in upstream":** nginx was started while the API was stopped. Run `docker compose up -d`.
- **"port is already allocated":** something else uses 8080, perhaps a container from session 1. `docker ps` shows which.
- **"password authentication failed":** the password is only applied when the volume is first created. If you changed `.env` later, run `docker compose down -v` to start fresh.

## Answers

<details>
<summary>Open after trying</summary>

**Which service can you reach?** Only `web`, because only it has `ports`. The API and database are reachable only by other containers on the same network. Fewer open doors means less to attack.

**A.** They were in the volume `tiny-shop_db-data`. `down` removes containers and the network, but not volumes.

**B.** Inside the API's container, `localhost` is the API's container. No database runs there, so the connection is refused. The API creates its table on startup, so it crashes and shows as `Exited`.

**C.** The page loads, but shows a 500 error: nginx and the API work, the database does not. No restart is needed, because the API opens a new connection on a later request.

**D.**
1. nginx serves the page itself, so it does not need the API.
2. nginx keeps trying to connect for 60 seconds by default, then gives a 504. On a busy site, each waiting request holds a connection open. They can pile up until nginx has none left, and then even the parts that work stop responding. Failing fast keeps one broken service from taking down the rest.

</details>

## My notes

- **Only services with `ports` are reachable from the laptop.** Containers on the same Compose network can always reach each other.
- **Container names** are project-service-number (`tiny-shop-web-1`). The number is there because a service can have several copies: `docker compose up -d --scale orders-api=3`. Never scale the database this way.
- **`docker compose exec web`** takes the service name; `docker exec tiny-shop-web-1` takes the container name. Same container, but plain `docker exec` needs `-it` for an interactive shell.
- **Service names work through Docker's own DNS** (`127.0.0.11`). `getent hosts orders-api` inside a container is a good first check when a connection fails.
- **"Connection refused"** means the machine was reached but nothing listens on that port. The API looked for the database in its own container.
- **Database missing at startup:** the API crashes and stays down. **Database lost while running:** requests fail, then recover without a restart.
- **Slow failures are worse than fast ones.** nginx waits 60 seconds by default. At 100 requests a second that is 6,000 waiting at once, which can use up all its connections and take down the parts that still work. Every call to another service needs a timeout chosen on purpose.
