import { useGameStore } from "@/store/gameStore";
export function useGameConnection() {
    return useGameStore((s) => s.status);
}
