import { apiFetch } from "@/lib/api-client";

type Action = "register" | "issue" | "checkin" | "preventive" | "corrective" | "intake" | "finish";
type Details = {
  name: string; location: string; holder: string | null; due: string | null;
  status: "ready" | "scheduled" | "workshop";
  history: { action: Action; note: string; at: string; actor: string }[];
};

export type Change = { code: string; version: number; action: Action; text?: string; due?: string;
  control?: string; location?: string; from?: string; until?: string; metric?: string; dimension?: string };
type Page = { items: { code: string; version: number; data: Details }[]; more: boolean; today: string };

export function getRecords(page: number) {
  return apiFetch<Page>("/api/v1/assets/records?page=" + page);
}

export function saveRecord(change: Change) {
  return apiFetch<{ code: string; version: number }>("/api/v1/assets/records", {
    method: "POST", body: JSON.stringify(change),
  });
}
