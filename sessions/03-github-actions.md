# Session 3: GitHub Actions

Run every command from the repository root, in PowerShell. Replace `YOUR-NAME` with your GitHub user name, in lowercase where it is part of an image name.

## The ideas

```
push --> test --+--> build + publish orders-api image
                +--> build + publish web image
```

- **CI (continuous integration):** every change is built and tested automatically, on a clean machine that has never seen your laptop.
- **Workflow, job, step:** a workflow is one file. It contains jobs, each running on its own fresh machine. A job contains steps, which run in order.
- **Registry:** a place to store images, as GitHub stores code. We use GitHub's own, `ghcr.io`.
- **Tag:** a label on an image. One image can have several, such as `sha-c934f93` and `latest`.

Read these first:

1. [ci.yml](../.github/workflows/ci.yml): the pipeline
2. [OrdersApiTests.cs](../tests/orders-api-tests/OrdersApiTests.cs): the tests, which start a real PostgreSQL

**Look for:** what stops a broken version from being published?

## Part 1: Run it on your laptop first

A pipeline mostly runs commands you could run yourself. Docker must be running:

```powershell
dotnet test --project tests/orders-api-tests
```

## Part 2: Put it on GitHub

Create a repository at https://github.com/new named `tiny-shop`. Choose **Public**, and do **not** add a README, .gitignore or license, because it has to start empty.

```powershell
git remote add origin https://github.com/YOUR-NAME/tiny-shop.git
```

```powershell
git push -u origin main
```

A browser window may ask you to sign in. Then open the **Actions** tab of your repository and watch the run.

**Questions while you wait:**

1. Which jobs ran at the same time, and which one had to wait?
2. Where did the password for the registry come from?

When it is done, your two images are listed under **Packages** on your GitHub profile.

## Part 3: Break it

### A. A mistake the tests catch

The shop wants to limit an order to 100 items. Make the change on a branch:

```powershell
git switch -c max-quantity
```

In `src/orders-api/Program.cs`, replace `request.Quantity < 1` with `request.Quantity > 100`. This is wrong on purpose: it adds the new rule but loses the old one.

```powershell
git commit -am "Limit orders to 100 items"
```

```powershell
git push -u origin max-quantity
```

GitHub shows a **Compare & pull request** button. Open the pull request and watch the checks.

1. Which test failed, and what does its message tell you?
2. What happened to the image jobs?
3. Look at the merge button. **Could you still merge?**

### B. Make the check mandatory

A failing check is only a warning until you make it a rule. In your repository, go to **Settings → Rules → Rulesets → New branch ruleset**:

- **Name:** `protect main`, with enforcement **Active**
- **Bypass list:** add **Repository admin**, so our end-of-session commits can still go straight to `main`
- **Target branches:** include the default branch
- **Rules:** tick **Require status checks to pass** and add `test`

Look at the pull request again. As the owner you can still bypass the rule, but only by saying so explicitly.

### C. Fix it

Change the condition so that both rules apply:

```csharp
request.Quantity is < 1 or > 100
```

Protect the new rule with a test. In `OrdersApiTests.cs`, add a line under `[InlineData("Keyboard", 0)]`:

```csharp
[InlineData("Keyboard", 101)]
```

```powershell
git commit -am "Keep the minimum quantity rule and test the maximum"
```

```powershell
git push
```

When the checks are green, merge the pull request on GitHub, then update your laptop:

```powershell
git switch main
```

```powershell
git pull
```

## Part 4: Release a version

A Git tag that starts with `v` publishes images with that version number:

```powershell
git tag v0.1.0
```

```powershell
git push origin v0.1.0
```

When the run has finished, make the API image public so that you can download it without signing in. Open the package `tiny-shop-orders-api` from your profile, then **Package settings → Change visibility**. Unlike a repository, **a public package cannot be made private again**, though you can delete it.

```powershell
docker pull ghcr.io/YOUR-NAME/tiny-shop-orders-api:0.1.0
```

Now trace it back to the code. Find `org.opencontainers.image.revision` in the output and compare it with `git log`:

```powershell
docker image inspect ghcr.io/YOUR-NAME/tiny-shop-orders-api:0.1.0 --format '{{json .Config.Labels}}'
```

**Question:** the pipeline also publishes the tag `latest`. Why is it risky to run `latest` in production?

## If something goes wrong

- **Push rejected, "would publish a private email address" (GH007):** your GitHub account hides your email. Tell me, and we will change the address on the commits.
- **"remote origin already exists":** run `git remote set-url origin https://github.com/YOUR-NAME/tiny-shop.git`.
- **`test` does not show up in the ruleset:** type the name in full. GitHub only suggests checks that ran recently.
- **`docker pull` says "denied" or "unauthorized":** the package is still private, or the name is not in lowercase.

## Answers

<details>
<summary>Open after trying</summary>

**What stops a broken version?** `needs: test` on the image job. If the tests fail, it is skipped.

**Part 2.**
1. `test` ran first. The two image jobs waited for it, then ran side by side, because `matrix` creates one job per service.
2. GitHub creates `GITHUB_TOKEN` for each run, and it stops working when the run ends. There is no password to store or leak. The job may publish packages only because it asks for `packages: write`.

**A.**
1. `An_invalid_order_is_rejected` with quantity 0. It expected `BadRequest` but got `Created`: an order for zero items was accepted.
2. They were skipped.
3. Yes. GitHub shows the failure but does not block the merge until a rule says so.

**Why not `latest`?** It moves. Two servers started on different days can run different code under the same name, you cannot tell which version is running, and there is no clear version to go back to. In production, use a fixed version such as `0.1.0` or the commit tag.

</details>

## My notes

