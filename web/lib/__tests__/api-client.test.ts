import { describe, expect, it, vi, beforeEach } from "vitest";

vi.mock("@/lib/env", () => ({
  getApiProxyUrl: () => "",
}));

vi.mock("@/lib/auth-api", () => ({
  getToken: () => null,
  removeToken: vi.fn(),
}));

import { ApiError, apiClient } from "@/lib/api-client";

describe("apiClient", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it("In non- JSON Only read once during error response body and extract the first valid error message", async () => {
    vi.spyOn(globalThis, "fetch").mockResolvedValue(
      new Response("System.InvalidOperationException: Current local directory root path for imports is not configured\r\n   at OpenDeepWiki.Services.Repositories.RepositoryService.EnsureLocalPathAllowed(String fullPath)\r\nHEADERS\r\n=======\r\nHost: localhost:5265", {
        status: 400,
        headers: {
          "Content-Type": "text/plain; charset=utf-8",
        },
      })
    );

    await expect(apiClient("/api/v1/repositories/submit-local", { method: "POST" })).rejects.toMatchObject({
      message: "Current local directory root path for imports is not configured",
      status: 400,
    } satisfies Partial<ApiError>);
  });

  it("At / In / On JSON Prioritize extraction and cleaning during error response message Field", async () => {
    vi.spyOn(globalThis, "fetch").mockResolvedValue(
      new Response(JSON.stringify({ message: "System.InvalidOperationException: Local directory is not within the allowed import whitelist\r\n   at Service.Handle()" }), {
        status: 400,
        headers: {
          "Content-Type": "application/json; charset=utf-8",
        },
      })
    );

    await expect(apiClient("/api/v1/repositories/submit-local", { method: "POST" })).rejects.toMatchObject({
      message: "Local directory is not within the allowed import whitelist",
      status: 400,
      data: { message: "System.InvalidOperationException: Local directory is not within the allowed import whitelist\r\n   at Service.Handle()" },
    } satisfies Partial<ApiError>);
  });
});
