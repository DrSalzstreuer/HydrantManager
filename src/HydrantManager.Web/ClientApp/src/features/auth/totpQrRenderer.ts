import QRCode from 'qrcode';

export async function renderTotpQrCodes(
  selector = '[data-authenticator-uri]',
  root: ParentNode = document
): Promise<void> {
  const containers = root.querySelectorAll<HTMLElement>(selector);

  for (const container of containers) {
    const uri = container.dataset.authenticatorUri;
    if (!uri) {
      continue;
    }

    const canvas = document.createElement('canvas');
    await QRCode.toCanvas(canvas, uri, {
      width: 196,
      margin: 1
    });

    container.replaceChildren(canvas);
  }
}
