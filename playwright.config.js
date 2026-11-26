import { defineConfig } from "@playwright/test";
const externalBaseUrl=process.env.PLAYWRIGHT_BASE_URL;
export default defineConfig({testDir:"./tests/e2e",timeout:90_000,outputDir:"./test-results",reporter:[["html",{outputFolder:"playwright-report",open:"never"}]],use:{baseURL:externalBaseUrl??"http://127.0.0.1:8787",trace:"retain-on-failure"},webServer:externalBaseUrl?undefined:{command:"./node_modules/.bin/cf dev -- --port 8787",url:"http://127.0.0.1:8787",reuseExistingServer:!process.env.CI,timeout:120_000}});
