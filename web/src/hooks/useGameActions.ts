import { gameConnection } from "@/services/gameConnection";
export function useGameActions() {
    return gameConnection;
}
