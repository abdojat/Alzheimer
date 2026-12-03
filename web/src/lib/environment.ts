export function serverOrigin(
    value = process.env.NEXT_PUBLIC_ALZHEIMER_SERVER_URL,
): string {
    if (!value) throw new Error("MissingServerUrl");
    try {
        const url = new URL(value);
        if (
            !["http:", "https:"].includes(url.protocol) ||
            url.username ||
            url.password ||
            url.search ||
            url.hash ||
            url.pathname !== "/"
        )
            throw new Error();
        if (
            typeof location !== "undefined" &&
            location.protocol === "https:" &&
            url.protocol !== "https:"
        )
            throw new Error();
        return url.origin;
    } catch {
        throw new Error("InvalidServerUrl");
    }
}
