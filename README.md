# Altra – Complete Backend Deployment & VPS Management Guide

This README documents the deployment, configuration, maintenance and API management of the Altra trading application.

It covers the complete workflow from connecting to the Oracle Cloud VPS to deploying backend changes, managing Docker, controlling API access through Nginx and maintaining Cloudflare Tunnel.

---

# 1. Project Architecture

```text
GitHub Repository
       |
       v
Oracle Cloud Ubuntu VPS
       |
       v
Cloudflare Quick Tunnel (HTTPS)
       |
       v
Nginx (Port 80)
       |
       v
ASP.NET Core Docker Container
       |
       v
Kite Trading API
```

### Project Structure

```text
~/altra/
    |
    |-- altra.BE/
    |     |-- Controllers/
    |     |-- Managers/
    |     |-- Program.cs
    |     |-- UserSession.cs
    |     |-- TradingConstants.cs
    |     |-- Dockerfile
    |     |-- altra.BE.csproj
    |
    |-- altra.FE/
    |
    |-- .git/
```

### Server Configuration

| Setting | Value |
|---|---|
| Cloud Provider | Oracle Cloud |
| Operating System | Ubuntu 24.04.5 LTS |
| SSH User | ubuntu |
| VPS Public IP | 130.210.12.88 |
| Project Directory | `~/altra` |
| Backend Directory | `~/altra/altra.BE` |
| Docker Container | `altra-backend` |
| Docker Image | `altra-backend:latest` |
| ASP.NET Port | 5000 |
| Nginx Port | 80 |
| Backend Binding | `127.0.0.1:5000` |
| Environment File | `/etc/altra/altra.env` |
| Nginx Configuration | `/etc/nginx/sites-available/default` |
| Deployment Branch | main |

---

# 2. Connect to VPS Using Windows PowerShell

Open PowerShell on your Windows computer.

```powershell
ssh -i "$HOME\Downloads\ssh-key-2026-11-29.key" ubuntu@130.210.12.88
```

After successful connection, you should see a terminal similar to:

```text
ubuntu@altra:~$
```

All Linux commands in this document should be executed after connecting to the VPS.

---

# 3. GitHub Backend Deployment

Whenever you push new backend code to GitHub, deploy the latest version using the following commands.

### Step 1 – Pull latest code

```bash
cd ~/altra
git pull origin main
```

### Step 2 – Navigate to backend

```bash
cd ~/altra/altra.BE
```

### Step 3 – Build updated Docker image

```bash
sudo docker build -t altra-backend:latest .
```

### Step 4 – Remove existing container

```bash
sudo docker rm -f altra-backend
```

### Step 5 – Start updated container

```bash
sudo docker run -d \
  --name altra-backend \
  --restart unless-stopped \
  --env-file /etc/altra/altra.env \
  -p 127.0.0.1:5000:5000 \
  altra-backend:latest
```

### Step 6 – Verify deployment

Check Docker container:

```bash
sudo docker ps
```

Check backend logs:

```bash
sudo docker logs --tail 50 altra-backend
```

Test backend through Nginx:

```bash
curl -i http://127.0.0.1/api/Altra/GetLoginURL
```

### Step 7 – Optional Docker cleanup

After confirming the new deployment works:

```bash
sudo docker image prune -f
```

### Important deployment notes

- The deployment branch is assumed to be `main`.
- The environment file is preserved when rebuilding the Docker image.
- Nginx configuration is not modified by Docker deployment.
- Cloudflare Tunnel does not need restarting after normal backend deployment.
- The container is recreated with the same name and port mapping.
- If the new image builds successfully but the new container fails to start, inspect Docker logs.

**Deployment sequence:**

```text
GitHub Push
    ↓
SSH into VPS
    ↓
Git Pull
    ↓
Docker Build
    ↓
Remove Old Container
    ↓
Start New Container
    ↓
Check Logs
    ↓
Test API
```

---

# 4. Docker Management

### Check running containers

```bash
sudo docker ps
```

### Check all containers

```bash
sudo docker ps -a
```

### View last 100 backend log lines

```bash
sudo docker logs --tail 100 altra-backend
```

### Follow live logs

```bash
sudo docker logs -f altra-backend
```

Press `Ctrl + C` to exit live logs.

### Restart backend

```bash
sudo docker restart altra-backend
```

### Stop backend

```bash
sudo docker stop altra-backend
```

### Start backend

```bash
sudo docker start altra-backend
```

### Remove container

```bash
sudo docker rm -f altra-backend
```

### List Docker images

```bash
sudo docker images
```

### Clean unused Docker images

```bash
sudo docker image prune -f
```

---

# 5. API Management Through Nginx

Nginx acts as a reverse proxy between Cloudflare Tunnel and the ASP.NET Core backend.

Configuration file:

```text
/etc/nginx/sites-available/default
```

There are two main API access modes.

- BLOCK: Reject all requests under `/api/` with HTTP 403.
- UNBLOCK: Forward all requests under `/api/` to ASP.NET Core.

## 5.1 Block All APIs

Run this command on the VPS:

```bash
sudo tee /etc/nginx/sites-available/default > /dev/null <<'EOF'
server {
    listen 80 default_server;
    listen [::]:80 default_server;
    server_name _;

    location /api/ {
        return 403;
    }

    location / {
        return 404;
    }
}
EOF

sudo nginx -t && sudo systemctl reload nginx
```

Expected result:

```text
HTTP 403 Forbidden
```

All API endpoints are now blocked through Nginx.

## 5.2 Unblock All APIs

Run:

```bash
sudo tee /etc/nginx/sites-available/default > /dev/null <<'EOF'
server {
    listen 80 default_server;
    listen [::]:80 default_server;
    server_name _;

    location /api/ {
        proxy_pass http://127.0.0.1:5000;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }

    location / {
        return 404;
    }
}
EOF

sudo nginx -t && sudo systemctl reload nginx
```

All API requests will now be forwarded to ASP.NET Core.

## 5.3 Verify Nginx Configuration

```bash
sudo nginx -t
```

Expected:

```text
syntax is ok
test is successful
```

Reload Nginx:

```bash
sudo systemctl reload nginx
```

Check Nginx service:

```bash
sudo systemctl status nginx
```

### Important

These block/unblock commands replace the entire default Nginx site configuration. They assume the current single-site configuration described in this README. If other sites or routes are added later, preserve them when updating this configuration.

Blocking through Nginx does not stop direct requests made from inside the VPS to the backend.

---

# 6. Check All API Statuses

Run this single command:

```bash
for api in GetLoginURL Login Logout Refresh PlaceOrder PlaceMarketOrder PlaceAfterMarketOrder CancelOrder; do
    printf "%-25s " "$api"
    curl -s -o /dev/null -w "%{http_code}\n" \
    "http://127.0.0.1/api/Altra/$api"
done
```

### API Endpoints

| API | Purpose |
|---|---|
| GetLoginURL | Generate Kite login URL |
| Login | Complete login/session creation |
| Logout | Logout |
| Refresh | Refresh session |
| PlaceOrder | Place regular order |
| PlaceMarketOrder | Place market order |
| PlaceAfterMarketOrder | Place after-market order |
| CancelOrder | Cancel an order |

### HTTP Status Reference

| Status | Meaning |
|---|---|
| 200 | Successful HTTP response |
| 400 | Bad request or missing parameters |
| 401 | Unauthorized |
| 403 | Blocked by Nginx or forbidden |
| 404 | Route not found |
| 405 | HTTP method not allowed |
| 500 | Backend server error |

**Important:** The test command sends GET requests. It checks HTTP routing and responses, not whether the API can successfully execute an order. Some endpoints may require POST or specific parameters.

Never use a real order request just to test connectivity.

---

# 7. Test Backend Directly and Through Nginx

### Direct ASP.NET Core test

```bash
curl -i http://127.0.0.1:5000/api/Altra/GetLoginURL
```

### Nginx test

```bash
curl -i http://127.0.0.1/api/Altra/GetLoginURL
```

Interpretation:

- If the direct request works but Nginx fails, investigate Nginx.
- If both fail, inspect the Docker container and backend logs.
- If Nginx returns 403, the API block configuration may be active.

---

# 8. Cloudflare Tunnel Management

Cloudflare Tunnel provides HTTPS access to the VPS without directly exposing the backend port 5000.

Current architecture:

```text
Frontend (GitHub Pages)
       |
       | HTTPS
       v
Cloudflare Quick Tunnel
       |
       v
Nginx (127.0.0.1:80)
       |
       v
ASP.NET Core (127.0.0.1:5000)
```

The tunnel runs this command:

```bash
cloudflared tunnel --url http://127.0.0.1:80 --no-autoupdate
```

## 8.1 Check whether Tunnel is Running

```bash
pgrep -af cloudflared
```

If a process is running, Cloudflare Tunnel is likely active.

## 8.2 Check Tunnel Logs

```bash
tail -50 ~/cloudflared.log
```

## 8.3 Start Tunnel if It Has Stopped

```bash
nohup cloudflared tunnel --url http://127.0.0.1:80 --no-autoupdate > ~/cloudflared.log 2>&1 < /dev/null &
```

Wait a few seconds:

```bash
sleep 8
```

## 8.4 Get Current Tunnel URL

```bash
grep -o 'https://[-a-z0-9]*\.trycloudflare\.com' ~/cloudflared.log | tail -1
```

The output should look like:

```text
https://example-name.trycloudflare.com
```

Use the actual URL returned by your server.

## 8.5 Test Tunnel

Replace `YOUR-TUNNEL-URL` with your current URL:

```bash
curl -i https://YOUR-TUNNEL-URL/api/Altra/GetLoginURL
```

## 8.6 When Does Cloudflare Tunnel Need Restarting?

| Operation | Restart Tunnel? |
|---|---|
| Push new backend code | No |
| Pull GitHub changes | No |
| Build Docker image | No |
| Replace Docker container | No |
| Restart Docker container | No |
| Block APIs in Nginx | No |
| Unblock APIs in Nginx | No |
| Nginx reload | No |
| VPS reboot | Check whether Tunnel starts automatically |
| Cloudflare process stops | Yes |
| Quick Tunnel URL changes | Update frontend URL |

**Important:** A Cloudflare Quick Tunnel uses a temporary hostname. If the tunnel process restarts, the URL may change. If that happens, update the frontend API base URL and redeploy the frontend.

The current Quick Tunnel is not guaranteed to restart automatically after a VPS reboot.

### Recommended future improvement

Set up a named Cloudflare Tunnel with a domain you control. This gives you a stable API hostname and avoids manually updating the frontend whenever a Quick Tunnel URL changes.

---

# 9. Environment Variables and Kite Credentials

Sensitive credentials are stored outside the Git repository:

```text
/etc/altra/altra.env
```

Example format:

```text
KITE_API_KEY=your_api_key
KITE_API_SECRET=your_api_secret
```

Do not put actual credentials in this README.

### Check file permissions

```bash
sudo ls -l /etc/altra/altra.env
```

### Secure the file

```bash
sudo chown root:root /etc/altra/altra.env
sudo chmod 600 /etc/altra/altra.env
```

### Important

- Never commit credentials to GitHub.
- Never expose Kite API secrets in frontend JavaScript.
- Never share access tokens or passwords in logs or screenshots.
- Rotate credentials if they have been accidentally exposed.

The Docker container receives these environment variables through:

```bash
--env-file /etc/altra/altra.env
```

---

# 10. Trading API Security

The Kite session is maintained on the VPS. This means that an unprotected public trading endpoint can potentially allow another person to place orders using that active session.

### Existing infrastructure protections

| Protection | Purpose |
|---|---|
| HTTPS through Cloudflare | Encrypts traffic in transit |
| Broker IP whitelist | Restricts broker API access to approved IP addresses |
| Backend bound to localhost | Prevents direct external access to port 5000 |
| Nginx API blocking | Temporarily disables public API access |

### Important security limitation

Cloudflare HTTPS and broker IP whitelisting do not authenticate individual users of your trading APIs.

When APIs are unblocked, anyone who can reach the public endpoint may be able to invoke unprotected trading operations.

### Recommended protections

1. Add application-level authentication.
2. Require authorization for all trading operations.
3. Keep Kite access tokens exclusively on the backend.
4. Change order-placement and cancellation operations to POST.
5. Validate order parameters on the backend.
6. Add rate limiting and order limits.
7. Maintain audit logs for order placement and cancellation.

Until these protections are implemented, use the Nginx BLOCK command when trading APIs should not be publicly accessible.

---

# 11. Nginx Recovery

If Nginx configuration becomes invalid, first inspect the error:

```bash
sudo nginx -t
```

A previously saved backup can be restored with:

```bash
sudo cp /etc/nginx/sites-available/default.backup /etc/nginx/sites-available/default
sudo nginx -t && sudo systemctl reload nginx
```

**Note:** The backup represents the configuration that existed when the backup was created. It may contain either the blocked or unblocked configuration.

If no valid backup is available, use the BLOCK or UNBLOCK configuration in Section 5.

---

# 12. Oracle Cloud Network Configuration

The VPS uses the Oracle Cloud public subnet and Internet Gateway.

Important network settings established:

| Setting | Configuration |
|---|---|
| Public IP | 130.210.12.88 |
| SSH | TCP port 22 |
| Nginx | TCP port 80 |
| ASP.NET Core | TCP port 5000, localhost only |
| Cloudflare Tunnel | Outbound tunnel connection |

### Important

- TCP port 80 must be permitted by the Oracle Cloud security list.
- SSH port 22 should ideally be restricted to your trusted public IP.
- Do not expose port 5000 publicly.
- The backend should remain bound to `127.0.0.1:5000`.
- The VPS public IP should remain stable if it is used for broker IP whitelisting.

### Verify VPS outbound public IP

```bash
curl -4 https://api.ipify.org
```

The broker whitelist should contain the actual public outbound IP returned by this command.

The VPS IP used for broker whitelisting is not your home or laptop IP.

---

# 13. Troubleshooting

### Problem: API returns 403

Check Nginx configuration:

```bash
sudo nginx -T | grep -A10 'location /api/'
```

The BLOCK configuration may be active.

### Problem: API returns 404

Check whether the correct API route exists in the ASP.NET controller and whether Nginx is forwarding `/api/`.

### Problem: API returns 400

The endpoint may require parameters or a particular HTTP method.

### Problem: API returns 500

Check backend logs:

```bash
sudo docker logs --tail 100 altra-backend
```

### Problem: Docker container is not running

```bash
sudo docker ps -a
sudo docker logs --tail 100 altra-backend
```

### Problem: Cloudflare returns Error 1033

The Cloudflare Tunnel process may have stopped or become disconnected.

Check:

```bash
pgrep -af cloudflared
tail -50 ~/cloudflared.log
```

Restart the Quick Tunnel using Section 8.3 if necessary.

If a new Quick Tunnel URL is generated, update the frontend API URL.

### Problem: Backend works locally but frontend fails

Check:

1. Current Cloudflare Tunnel URL.
2. Frontend API base URL.
3. Nginx configuration.
4. Docker container status.
5. CORS origin in `Program.cs`.

The frontend origin currently configured in the backend is:

```text
https://suveenkumar.github.io
```

CORS origin values should contain the website origin, not an individual page path.

---

# 14. Quick Command Reference

| Task | Command |
|---|---|
| Connect to VPS | `ssh -i "$HOME\Downloads\ssh-key-2026-11-29.key" ubuntu@130.210.12.88` |
| Pull GitHub changes | `cd ~/altra && git pull origin main` |
| Build Docker image | `sudo docker build -t altra-backend:latest .` |
| Check containers | `sudo docker ps` |
| View backend logs | `sudo docker logs --tail 50 altra-backend` |
| Restart backend | `sudo docker restart altra-backend` |
| Check Nginx | `sudo nginx -t` |
| Reload Nginx | `sudo systemctl reload nginx` |
| Test API | `curl -i http://127.0.0.1/api/Altra/GetLoginURL` |
| Check all APIs | See Section 6 |
| Block APIs | See Section 5.1 |
| Unblock APIs | See Section 5.2 |
| Check Cloudflare Tunnel | `pgrep -af cloudflared` |
| View Tunnel logs | `tail -50 ~/cloudflared.log` |
| Check public IP | `curl -4 https://api.ipify.org` |

---

# 15. Daily Operational Workflow

### When backend code changes

```text
Push code to GitHub
       ↓
Connect to VPS using SSH
       ↓
Git Pull
       ↓
Docker Build
       ↓
Remove old container
       ↓
Start updated container
       ↓
Check Docker logs
       ↓
Test GetLoginURL
```

Cloudflare Tunnel does not need restarting for normal backend deployments.

### When trading APIs should be disabled

```text
Connect to VPS using SSH
       ↓
Run BLOCK command
       ↓
Verify HTTP 403
```

### When trading APIs should be enabled

```text
Connect to VPS using SSH
       ↓
Run UNBLOCK command
       ↓
Verify API responses
```

### When Cloudflare Tunnel stops

```text
Connect to VPS using SSH
       ↓
Check cloudflared process
       ↓
Restart Quick Tunnel if necessary
       ↓
Get current Tunnel URL
       ↓
Update frontend API URL if it changed
```

---

# Final Notes

- GitHub stores the source code.
- Oracle Cloud hosts the backend.
- Docker runs the ASP.NET Core application.
- Nginx forwards or blocks API requests.
- Cloudflare Tunnel provides HTTPS access.
- Kite API handles broker login and trading operations.
- `/etc/altra/altra.env` stores sensitive backend credentials.

**Most important operational rule:** Deploying backend changes does not require restarting Cloudflare Tunnel. Only restart the tunnel if its process stops or its connection fails.

**Most important security rule:** Keep public trading APIs blocked when they are not needed until proper application-level authentication and authorization are implemented.
