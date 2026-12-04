import type { Metadata, Viewport } from "next";
import "@/index.css";
export const metadata: Metadata = {
    title: "Alzheimer — a little memory, a little mischief",
    description:
        "The multiplayer memory card game. Gather your friends around the table.",
    icons: { icon: "/images/alzheimer-party.svg" },
};
export const viewport: Viewport = { width: "device-width", initialScale: 1 };
export default function RootLayout({
    children,
}: {
    children: React.ReactNode;
}) {
    return (
        <html suppressHydrationWarning>
            <body>{children}</body>
        </html>
    );
}
