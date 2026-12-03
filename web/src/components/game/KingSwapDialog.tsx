"use client";
import { useTranslations } from "next-intl";
import { Modal } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
export function KingSwapDialog({
    open,
    onOpenChange,
    onConfirm,
    pending,
    own,
    target,
}: {
    open: boolean;
    onOpenChange: (open: boolean) => void;
    onConfirm: () => void;
    pending: boolean;
    own: string;
    target: string;
}) {
    const t = useTranslations();
    return (
        <Modal
            open={open}
            onOpenChange={onOpenChange}
            title={t("confirmSwap")}
            description={t("swapHint")}
        >
            <p>
                {own} ⇄ {target}
            </p>
            <div className="actions">
                <Button disabled={pending} onClick={onConfirm}>
                    {t("confirm")}
                </Button>
                <Button variant="secondary" onClick={() => onOpenChange(false)}>
                    {t("cancel")}
                </Button>
            </div>
        </Modal>
    );
}
