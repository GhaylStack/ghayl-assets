import { apiFetch } from "@/lib/api-client";

export type Action = "register" | "issue" | "transfer" | "checkin" | "preventive" | "corrective" |
  "intake" | "finish" | "retire" | "move" | "classify" | "missing" | "found" | "plan" | "cancelPlan";

type Details = {
  name: string; location: string; category?: string; holder: string | null; due: string | null;
  status: "ready" | "scheduled" | "workshop" | "retired";
  nextService?: string; intervalDays?: number; exception?: string;
  history: { action: Action; note: string; at: string; actor: string; location?: string;
    category?: string; due?: string; intervalDays?: number }[];
};

export type Change = { code: string; version: number; action: Action; text?: string; due?: string;
  category?: string; location?: string; intervalDays?: number };
type Page = { items: { id: string; code: string; version: number; data: Details }[]; more: boolean; today: string };

export function getUnits() {
  return apiFetch<{ id: string; name: string; arabicName?: string }[]>("/api/v1/assets/units");
}

export function getRecords(unitId: string, page: number, filter: string, search: string) {
  const query = new URLSearchParams({ unitId, page: String(page) });
  if (filter) query.set("filter", filter);
  if (search) query.set("search", search);
  return apiFetch<Page>("/api/v1/assets/records?" + query);
}

export function saveRecord(unitId: string, change: Change) {
  return apiFetch<{ code: string; version: number }>("/api/v1/assets/records?" + new URLSearchParams({ unitId }), {
    method: "POST", body: JSON.stringify(change),
  });
}
