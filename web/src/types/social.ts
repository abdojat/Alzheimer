export interface Contact {
    name: string;
    status: "friend" | "incoming" | "outgoing";
    unread: number;
    justAccepted: boolean;
    atTable: boolean;
}
export interface Inbox {
    name: string;
    contacts: Contact[];
    invites: { id: string; from: string; code: string; expiresAt: number }[];
}
export interface ChatLine {
    sender: string;
    body: string;
    sentAt: number;
}
export type FriendAction = "request" | "accept" | "decline" | "cancel" | "remove" | "seen";
export interface SocialMethods {
    SignInV1: { args: [string, string, boolean]; result: { name: string; token: string } };
    SignOutV1: { args: []; result: void };
    SocialInboxV1: { args: []; result: Inbox };
    FindPlayersV1: { args: [string]; result: string[] };
    FriendV1: { args: [string, FriendAction]; result: void };
    InviteV1: { args: [string]; result: void };
    DeclineInviteV1: { args: [string]; result: void };
    MessagesV1: { args: [string]; result: ChatLine[] };
    SendMessageV1: { args: [string, string]; result: void };
}
