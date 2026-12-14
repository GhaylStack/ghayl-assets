import { apiFetch } from "@/lib/api-client";

export type Action = "register" | "issue" | "transfer" | "checkin" | "preventive" | "corrective" |
  "intake" | "finish" | "retire" | "move" | "classify" | "missing" | "found" | "plan" | "cancelPlan" | "scan" | "charge";

type Charge = {
  itemCode: string; sourceLine: string; unit: "piece" | "hour";
  quantity: number; unitPrice: number; currency: string;
};

type Report = { complete: false } | {
  complete: true; start: string; end: string; custodyHours: number; workshopHours: number; utilization: number | null;
  completedCorrectiveRepairs?: number | null; meanCorrectiveRepairHours?: number | null;
  totals?: Record<string, number> | null; chargeCount?: number; moreIntervals: boolean;
  intervals: { kind: "custody" | "workshop"; start: string; end?: string }[];
};

export function getReport(unitId: string, reportId: string) {
  return apiFetch<Report>("/api/v1/assets/records?" + new URLSearchParams({ unitId, reportId }));
}

type Details = {
  name: string; location: string; category?: string; holder: string | null; due: string | null;
  status: "ready" | "scheduled" | "workshop" | "retired";
  serviceType?: "corrective" | "preventive"; technician?: string;
  nextService?: string; intervalDays?: number; exception?: string;
  history: { previousHolder?: string; holder?: string; action: Action; note: string; at: string; actor: string; location?: string; charge?: Charge;
    category?: string; due?: string; intervalDays?: number; serviceType?: "corrective" | "preventive"; technician?: string }[];
};

export type Change = { code: string; version: number; action: Action; text?: string; due?: string;
  category?: string; location?: string; intervalDays?: number; charge?: Charge };
type Page = { items: { observed?: string; id: string; code: string; version: number; data: Details }[]; more: boolean; today: string };

export function getUnits() {
  return apiFetch<{ id: string; name: string; arabicName?: string }[]>("/api/v1/assets/units");
}

export function getRecords(unitId: string, page: number, filter: string, fields: Record<string, string>) {
  const query = new URLSearchParams({ unitId, page: String(page) });
  if (filter) query.set("filter", filter);
  for (const [key, value] of Object.entries(fields)) if (value) query.set(key, value);
  return apiFetch<Page>("/api/v1/assets/records?" + query);
}

export function saveRecord(unitId: string, change: Change, round: string) {
  return apiFetch<{ code: string; version: number }>("/api/v1/assets/records?" + new URLSearchParams(round ? { unitId, round } : { unitId }), {
    method: "POST", body: JSON.stringify(change),
  });
}

export function getHistory(unitId: string, historyId: string, page: number) {
  const params = new URLSearchParams({ unitId, historyId, page: String(page) });
  return apiFetch<{ more: boolean; items: { sequence: number; movement: Details["history"][number] }[] }>(
    "/api/v1/assets/records?" + params);
}
