Connect to server using Powershell-
ssh -i "$HOME\Downloads\ssh-key-2026-11-29.key" ubuntu@130.210.12.88

Whenever you push new backend changes to GitHub, SSH into your Ubuntu VPS and run these commands to pull the latest code, rebuild the Docker image, and restart the container.
Complete deployment commands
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
