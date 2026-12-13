#!/bin/bash
set -e

tar -xzf Mensch.Id.API.tar.gz
sudo cp /var/www/test/mensch-id/api/appsettings.json /var/www/test/mensch-id-appsettings.json.bak
sudo cp /var/www/test/mensch-id/frontend/events.json /var/www/test/mensch-id-events.json.bak
sudo rm -rf /var/www/test/mensch-id/api
sudo rm -rf /var/www/test/mensch-id/frontend
sudo cp -R publish /var/www/test/mensch-id/api
sudo cp /var/www/test/mensch-id-appsettings.json.bak /var/www/test/mensch-id/api/appsettings.json
sudo rm -rf publish


tar -xzf Mensch.Id.Frontend.tar.gz
sudo cp -R dist /var/www/test/mensch-id/frontend
sudo cp /var/www/test/mensch-id-events.json.bak /var/www/test/mensch-id/frontend/events.json
sudo rm -rf dist
mv Mensch.Id*.tar.gz deployment-backups/
sudo chown www-data -R /var/www/test/mensch-id
sudo chmod 555 -R /var/www/test/mensch-id
sudo systemctl restart mensch-id-api-test.service


