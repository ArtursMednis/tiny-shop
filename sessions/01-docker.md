# Session 1: Run the Orders API in Docker

Run every command from the repository root, in PowerShell.

## The ideas

- **Image:** a read-only package holding your app and everything it needs to run. Think of a class.
- **Container:** a running instance of an image. Think of an object. You can start many from one image.
- **Layer:** each build step that changes files adds a layer. Docker reuses unchanged layers, so rebuilds are fast.
- **Port mapping:** a container has its own network. `-p 8080:8080` connects a port on your laptop (left) to one in the container (right).

Read [Dockerfile](../src/orders-api/Dockerfile) before you start. It has two stages: one compiles, the other is what you ship.

## Part 1: Build it and run it

Build the image:

```powershell
docker build -t orders-api:v1 src/orders-api
```

Start a container in the background:

```powershell
docker run -d --name orders -p 8080:8080 orders-api:v1
```

Open http://localhost:8080. The `host` value is the container's ID, not your laptop's name.

Create an order, then list all orders:

```powershell
Invoke-RestMethod http://localhost:8080/orders -Method Post -ContentType application/json -Body '{"product":"Keyboard","quantity":2}'
```

```powershell
Invoke-RestMethod http://localhost:8080/orders
```

## Part 2: Look inside

What is running, and what has it logged?

```powershell
docker ps
```

```powershell
docker logs orders
```

Which files are in there, and which user is the app running as?

```powershell
docker exec orders ls /app
```

```powershell
docker exec orders whoami
```

Which layers make up the image?

```powershell
docker history orders-api:v1
```

**Think about it:** what does that user mean if someone finds a hole in the app? We fix it in session 8.

## Part 3: Break it

Predict the result before running each one.

### A. Lose the data

Restart the container, then list the orders:

```powershell
docker restart orders
```

```powershell
Invoke-RestMethod http://localhost:8080/orders
```

**Question:** where were the orders stored, and would writing them to a file inside the container be enough?

### B. An app nobody can reach

This starts a second container in which the app listens on `localhost`:

```powershell
docker run -d --name orders-broken -p 8081:8080 -e ASPNETCORE_URLS=http://localhost:8080 orders-api:v1
```

```powershell
Invoke-RestMethod http://localhost:8081
```

`docker ps` says it is running. Use `docker logs orders-broken` and compare it with `docker logs orders` to find the cause. Then start a third container, on port 8082, that works.

### C. Rebuild and see the cache

Build again without changing anything and look for `CACHED`:

```powershell
docker build -t orders-api:v1 src/orders-api
```

Now change any text in `Program.cs` and build again. **Question:** which steps ran again, and did the NuGet restore need to? We improve this in session 8.

## Part 4: Clean up

```powershell
docker rm -f orders orders-broken
```

Remove your third container the same way. The image stays, ready for session 2.

Write your notes at the bottom of this file, then save your work in Git:

```powershell
git add .
```

```powershell
git commit -m "Session 1: Orders API in Docker"
```

## Answers

<details>
<summary>Open after trying</summary>

**The user:** `whoami` says `root`. An attacker who takes over the app gets more power inside the container than the app ever needed.

**A.** The orders were in the process's memory, and a restart starts a new process. A file inside the container would survive a restart, but not `docker rm`, and every new release replaces the container. Data has to live outside it: a database with a volume, which is session 2.

**B.** Inside a container, `localhost` means the container itself. Docker forwards your request to the container's network address, where nothing is listening. The log shows `http://localhost:8080` instead of `http://[::]:8080`. An app in a container must listen on all addresses:

```powershell
docker run -d --name orders-fixed -p 8082:8080 -e ASPNETCORE_URLS=http://+:8080 orders-api:v1
```

Leaving the variable out works too, because .NET images listen on all addresses, port 8080, by default.

**C.** `COPY . .` copies all the source, so any change makes that layer and everything after it run again. `dotnet publish` includes the restore, so that is repeated too, although no package changed.

</details>

## My notes


- **Does root matter in a container?** The most valuable things (database password, other services) are reachable without root. But containers share the host's kernel, so root does far more damage if someone breaks out. Second line of defence, cheap to add.
- **`localhost` inside a container is that container only.** To be reachable, an app must listen on all addresses: `http://+:8080` or `0.0.0.0`.
- **Building an image never changes running containers.** They keep the old image until replaced, so two versions can run side by side.
- **Cache changes speed, not the result.** The first changed step makes the later steps in that stage run again.
- **Files in a container** survive a restart but not `docker rm`. Anything worth keeping goes in a volume.
