"use client";

import { useEffect } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { useAuth } from "@/contexts/auth-context";
import { Loader2 } from "lucide-react";

export default function AuthCallbackPage() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { loginWithToken } = useAuth();

  useEffect(() => {
    const token = searchParams.get("token");
    const expiresIn = searchParams.get("expiresIn");
    const error = searchParams.get("error");

    if (error) {
      router.push(`/auth?error=${encodeURIComponent(error)}`);
      return;
    }

    if (!token) {
      router.push("/auth?error=missing_token");
      return;
    }

    // Store token and redirect
    loginWithToken(token, expiresIn ? parseInt(expiresIn) : undefined);
    router.push("/");
  }, [searchParams, router, loginWithToken]);

  return (
    <div className="flex min-h-screen items-center justify-center">
      <div className="text-center space-y-4">
        <Loader2 className="h-8 w-8 animate-spin mx-auto text-primary" />
        <p className="text-muted-foreground">Completing authentication...</p>
      </div>
    </div>
  );
}
