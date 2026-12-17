import { act, renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { useToast } from "./useToast";

afterEach(() => {
  vi.useRealTimers();
});

describe("useToast", () => {
  it("shows a toast and auto-dismisses after 8 seconds", () => {
    vi.useFakeTimers();
    const { result } = renderHook(() => useToast());

    act(() => {
      result.current.showToast({ message: "Domingo confirmado." });
    });
    expect(result.current.toast?.message).toBe("Domingo confirmado.");

    act(() => {
      vi.advanceTimersByTime(8000);
    });
    expect(result.current.toast).toBeNull();
  });

  it("dismisses toast manually", () => {
    const { result } = renderHook(() => useToast());

    act(() => {
      result.current.showToast({ message: "Troca feita." });
    });
    expect(result.current.toast?.message).toBe("Troca feita.");

    act(() => {
      result.current.dismissToast();
    });
    expect(result.current.toast).toBeNull();
  });
});
