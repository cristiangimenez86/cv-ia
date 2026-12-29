export async function downloadCvPdfClient(
  fetchUrl: string,
  fileStem: string,
): Promise<boolean> {
  try {
    const res = await fetch(fetchUrl, { cache: "no-store" });
    if (!res.ok) {
      return false;
    }
    const blob = await res.blob();
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `${fileStem}.pdf`;
    a.rel = "noopener";
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
    return true;
  } catch {
    return false;
  }
}
