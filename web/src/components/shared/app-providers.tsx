"use client";
import { useState, type ReactNode } from "react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ThemeProvider } from "next-themes";
import { MotionConfig } from "framer-motion";
import { usePreferencesStore } from "@/store/preferencesStore";
export function AppProviders({ children }: { children: ReactNode }) {
    const [query] = useState(
        () =>
            new QueryClient({
                defaultOptions: {
                    queries: { retry: 1, refetchOnWindowFocus: false },
                },
            }),
    );
    const reduced = usePreferencesStore((s) => s.reducedAnimations);
    return (
        <QueryClientProvider client={query}>
            <ThemeProvider attribute="class" defaultTheme="dark" enableSystem>
                <MotionConfig reducedMotion={reduced ? "always" : "user"}>
                    {children}
                </MotionConfig>
            </ThemeProvider>
        </QueryClientProvider>
    );
}
