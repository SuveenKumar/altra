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


## You can use these two simple SSH commands to block and unblock all API access through Nginx.

1. BLOCK all APIs
sudo sed -i '/location \/api\/ {/,/^[[:space:]]*}/c\    location /api/ { return 403; }' /etc/nginx/sites-available/default && sudo nginx -t && sudo systemctl reload nginx


2. UNBLOCK all APIs
sudo sed -i 's|location /api/ { return 403; }|location /api/ {\n        proxy_pass http://127.0.0.1:5000;\n        proxy_http_version 1.1;\n        proxy_set_header Host $host;\n        proxy_set_header X-Real-IP $remote_addr;\n        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;\n        proxy_set_header X-Forwarded-Proto $scheme;\n    }|' /etc/nginx/sites-available/default && sudo nginx -t && sudo systemctl reload nginx

2. CHECK status of all APIs
for api in GetLoginURL Login Logout Refresh PlaceOrder PlaceMarketOrder PlaceAfterMarketOrder CancelOrder; do printf "%-25s " "$api"; curl -s -o /dev/null -w "%{http_code}\n" "http://127.0.0.1/api/Altra/$api"; done
