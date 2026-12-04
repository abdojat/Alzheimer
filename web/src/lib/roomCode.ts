// Keep room codes as text: leading zeroes are part of the server-generated code.
export function roomCodeInput(value: string): string {
    return value
        .replace(/[\u0660-\u0669\u06f0-\u06f9]/g, digit =>
            String(digit.charCodeAt(0) - (digit.charCodeAt(0) <= 0x0669 ? 0x0660 : 0x06f0)))
        .replace(/[^0-9]/g, "")
        .slice(0, 6);
}
