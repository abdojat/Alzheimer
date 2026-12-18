import { defineConfig } from "@playwright/test";
export default defineConfig({
    testDir: "./e2e",
    timeout: 90000,
    workers: 1,
    use: {
        baseURL: "http://localhost:3100",
        browserName: "chromium",
        trace: "retain-on-failure",
    },
    webServer: [
        {
            command:
                "dotnet run --project ../tests/Alzheimer.Web.TestServer --no-launch-profile --urls http://localhost:5067",
            url: "http://localhost:5067/health",
            stdout: "pipe",
            reuseExistingServer: false,
            timeout: 120000,
        },
        {
            command: "npx next dev --hostname 127.0.0.1 --port 3100",
            url: "http://localhost:3100/en",
            env: { NEXT_PUBLIC_ALZHEIMER_SERVER_URL: "http://localhost:5067" },
            reuseExistingServer: false,
            timeout: 120000,
        },
    ],
});
