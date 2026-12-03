import { cva, type VariantProps } from "class-variance-authority";
import type { ButtonHTMLAttributes } from "react";
import { cn } from "@/lib/utils";
const variants = cva("button", {
    variants: {
        variant: {
            primary: "primary",
            secondary: "secondary",
            danger: "danger",
            ghost: "ghost",
        },
    },
    defaultVariants: { variant: "primary" },
});
export function Button({
    className,
    variant,
    ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & VariantProps<typeof variants>) {
    return (
        <button className={cn(variants({ variant }), className)} {...props} />
    );
}
