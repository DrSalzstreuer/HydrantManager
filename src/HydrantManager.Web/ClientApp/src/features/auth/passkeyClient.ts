import { AxiosError } from 'axios';
import { httpClient } from '@core/http';

interface ServerErrorBody {
  error?: string;
}

interface PasskeyLoginResponse {
  redirectUrl: string;
}

interface JsonCredentialDescriptor {
  id: string;
  type: PublicKeyCredentialType;
  transports?: AuthenticatorTransport[];
}

interface JsonCreationOptions {
  rp: PublicKeyCredentialRpEntity;
  user: {
    id: string;
    name: string;
    displayName: string;
  };
  challenge: string;
  pubKeyCredParams: PublicKeyCredentialParameters[];
  timeout?: number;
  excludeCredentials?: JsonCredentialDescriptor[];
  authenticatorSelection?: AuthenticatorSelectionCriteria;
  attestation?: AttestationConveyancePreference;
  extensions?: AuthenticationExtensionsClientInputs;
}

interface JsonRequestOptions {
  challenge: string;
  timeout?: number;
  rpId?: string;
  allowCredentials?: JsonCredentialDescriptor[];
  userVerification?: UserVerificationRequirement;
  extensions?: AuthenticationExtensionsClientInputs;
}

interface PublicKeyCredentialWithJson {
  parseCreationOptionsFromJSON?: (
    options: JsonCreationOptions
  ) => PublicKeyCredentialCreationOptions;
  parseRequestOptionsFromJSON?: (options: JsonRequestOptions) => PublicKeyCredentialRequestOptions;
}

function base64UrlToArrayBuffer(base64Url: string): ArrayBuffer {
  const paddingLength = (4 - (base64Url.length % 4)) % 4;
  const normalized = (base64Url + '='.repeat(paddingLength)).replace(/-/g, '+').replace(/_/g, '/');

  const binary = window.atob(normalized);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i += 1) {
    bytes[i] = binary.charCodeAt(i);
  }
  return bytes.buffer;
}

function arrayBufferToBase64Url(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  let binary = '';
  for (const byte of bytes) {
    binary += String.fromCharCode(byte);
  }
  return window.btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function mapDescriptors(
  descriptors?: JsonCredentialDescriptor[]
): PublicKeyCredentialDescriptor[] | undefined {
  return descriptors?.map((descriptor) => ({
    id: base64UrlToArrayBuffer(descriptor.id),
    type: descriptor.type,
    transports: descriptor.transports
  }));
}

function toCreationOptions(json: JsonCreationOptions): PublicKeyCredentialCreationOptions {
  const api = PublicKeyCredential as unknown as PublicKeyCredentialWithJson;
  if (typeof api.parseCreationOptionsFromJSON === 'function') {
    return api.parseCreationOptionsFromJSON(json);
  }

  return {
    rp: json.rp,
    user: {
      id: base64UrlToArrayBuffer(json.user.id),
      name: json.user.name,
      displayName: json.user.displayName
    },
    challenge: base64UrlToArrayBuffer(json.challenge),
    pubKeyCredParams: json.pubKeyCredParams,
    timeout: json.timeout,
    excludeCredentials: mapDescriptors(json.excludeCredentials),
    authenticatorSelection: json.authenticatorSelection,
    attestation: json.attestation,
    extensions: json.extensions
  };
}

function toRequestOptions(json: JsonRequestOptions): PublicKeyCredentialRequestOptions {
  const api = PublicKeyCredential as unknown as PublicKeyCredentialWithJson;
  if (typeof api.parseRequestOptionsFromJSON === 'function') {
    return api.parseRequestOptionsFromJSON(json);
  }

  return {
    challenge: base64UrlToArrayBuffer(json.challenge),
    timeout: json.timeout,
    rpId: json.rpId,
    allowCredentials: mapDescriptors(json.allowCredentials),
    userVerification: json.userVerification,
    extensions: json.extensions
  };
}

function serializeAttestationCredential(credential: PublicKeyCredential): string {
  if (typeof credential.toJSON === 'function') {
    return JSON.stringify(credential.toJSON());
  }

  const response = credential.response as AuthenticatorAttestationResponse;
  const transports =
    typeof response.getTransports === 'function' ? response.getTransports() : undefined;

  return JSON.stringify({
    id: credential.id,
    rawId: arrayBufferToBase64Url(credential.rawId),
    type: credential.type,
    authenticatorAttachment: credential.authenticatorAttachment,
    response: {
      clientDataJSON: arrayBufferToBase64Url(response.clientDataJSON),
      attestationObject: arrayBufferToBase64Url(response.attestationObject),
      transports
    },
    clientExtensionResults: credential.getClientExtensionResults()
  });
}

function serializeAssertionCredential(credential: PublicKeyCredential): string {
  if (typeof credential.toJSON === 'function') {
    return JSON.stringify(credential.toJSON());
  }

  const response = credential.response as AuthenticatorAssertionResponse;
  return JSON.stringify({
    id: credential.id,
    rawId: arrayBufferToBase64Url(credential.rawId),
    type: credential.type,
    authenticatorAttachment: credential.authenticatorAttachment,
    response: {
      clientDataJSON: arrayBufferToBase64Url(response.clientDataJSON),
      authenticatorData: arrayBufferToBase64Url(response.authenticatorData),
      signature: arrayBufferToBase64Url(response.signature),
      userHandle: response.userHandle ? arrayBufferToBase64Url(response.userHandle) : null
    },
    clientExtensionResults: credential.getClientExtensionResults()
  });
}

function extractPasskeyError(error: unknown): string {
  if (error instanceof AxiosError) {
    const body = error.response?.data as ServerErrorBody | undefined;
    if (body?.error) {
      return body.error;
    }
  }

  if (error instanceof DOMException && error.name === 'NotAllowedError') {
    return 'Passkey-Vorgang abgebrochen oder Zeitüberschreitung.';
  }

  return error instanceof Error ? error.message : 'Passkey-Vorgang fehlgeschlagen.';
}

export async function signInWithPasskey(returnUrl?: string): Promise<string> {
  if (!window.PublicKeyCredential) {
    throw new Error('Dieser Browser unterstützt keine Passkeys (WebAuthn).');
  }

  try {
    const optionsResponse = await httpClient.post<JsonRequestOptions>(
      '/Account/PasskeyRequestOptions'
    );
    const publicKey = toRequestOptions(optionsResponse.data);
    const credential = await navigator.credentials.get({ publicKey });

    if (!(credential instanceof PublicKeyCredential)) {
      throw new Error('Kein Passkey ausgewählt.');
    }

    const loginResponse = await httpClient.post<PasskeyLoginResponse>('/Account/PasskeyLogin', {
      credentialJson: serializeAssertionCredential(credential),
      returnUrl
    });

    return loginResponse.data.redirectUrl;
  } catch (error) {
    throw new Error(extractPasskeyError(error), { cause: error });
  }
}

export async function registerPasskey(name: string): Promise<void> {
  if (!window.PublicKeyCredential) {
    throw new Error('Dieser Browser unterstützt keine Passkeys (WebAuthn).');
  }

  try {
    const optionsResponse = await httpClient.post<JsonCreationOptions>(
      '/Account/Manage/PasskeyCreationOptions'
    );
    const publicKey = toCreationOptions(optionsResponse.data);
    const credential = await navigator.credentials.create({ publicKey });

    if (!(credential instanceof PublicKeyCredential)) {
      throw new Error('Passkey-Erstellung wurde abgebrochen.');
    }

    await httpClient.post('/Account/Manage/RegisterPasskey', {
      credentialJson: serializeAttestationCredential(credential),
      name
    });
  } catch (error) {
    throw new Error(extractPasskeyError(error), { cause: error });
  }
}
