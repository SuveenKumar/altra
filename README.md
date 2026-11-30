# Connect to server using Powershell-
ssh -i "$HOME\Downloads\ssh-key-2026-11-29.key" ubuntu@Public_IP

# Complete deployment commands
cd ~/altra

# Pull latest backend changes
git pull origin main

# Go to backend directory
cd ~/altra/altra.BE

# Build updated Docker image
sudo docker build -t altra-backend:latest .

# Remove old running container
sudo docker rm -f altra-backend

# Start container with updated image
sudo docker run -d \
  --name altra-backend \
  --restart unless-stopped \
  --env-file /etc/altra/altra.env \
  -p 127.0.0.1:5000:5000 \
  altra-backend:latest


Verify deployment
# Check container status
sudo docker ps

# Check backend logs
sudo docker logs --tail 50 altra-backend

# Test API
curl -i http://127.0.0.1/api/Altra/GetLoginURL


Optional: clean up old Docker images
After confirming the new deployment works:
sudo docker image prune -f


Important notes
- These commands assume your Git branch is main. If your deployment branch differs, replace main.
- Your /etc/altra/altra.env file is preserved; rebuilding the image does not delete it.
- Your Nginx configuration and Cloudflare Tunnel are not changed.
- The container is restarted with the same name and port mapping.
Tip: Save the deployment commands as a script called deploy.sh so future deployments require only:
./deploy.sh


# Altra Backend – API Management

Use the following commands on the Ubuntu VPS through SSH.

## 1. Block All APIs

Blocks all `/api/` endpoints with HTTP 403.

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

## 2. Unblock All APIs

Forwards all `/api/` requests to the ASP.NET backend.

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

## 3. Check All API Statuses

```bash
for api in GetLoginURL Login Logout Refresh PlaceOrder PlaceMarketOrder PlaceAfterMarketOrder CancelOrder; do
    printf "%-25s " "$api"
    curl -s -o /dev/null -w "%{http_code}\n" \
    "http://127.0.0.1/api/Altra/$api"
done
```

## 4. Check Nginx Status

```bash
sudo systemctl status nginx
```

## 5. Check Backend Docker Status

```bash
sudo docker ps
```

## 6. View Backend Logs

```bash
sudo docker logs --tail 50 altra-backend
```

## Important Notes

- `403` = API blocked by Nginx.
- `200` = Successful HTTP response.
- `400` = Request may be missing required parameters.
- `404` = API route not found.
- `405` = HTTP method not allowed.
- `500` = Backend error.
- API status checks use GET requests and do not verify successful order execution.
- Keep the backend bound to `127.0.0.1:5000`.
- Blocking through Nginx does not stop direct requests from inside the VPS to the backend.

**Security warning:** Unblocking APIs makes the trading endpoints publicly reachable through your tunnel. Do not leave them unprotected while your Kite session is active.
