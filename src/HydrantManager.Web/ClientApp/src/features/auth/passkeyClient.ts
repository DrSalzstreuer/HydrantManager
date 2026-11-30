import { ApiError } from '@core/http';
import {
  authApi,
  type JsonCreationOptions,
  type JsonCredentialDescriptor,
  type JsonRequestOptions
} from './authApiController';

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
  for (let index = 0; index < binary.length; index += 1) {
    bytes[index] = binary.charCodeAt(index);
  }
  return bytes.buffer;
}

function arrayBufferToBase64Url(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  let binary = '';
  for (const byteValue of bytes) {
    binary += String.fromCharCode(byteValue);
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
  const credentialApi = PublicKeyCredential as unknown as PublicKeyCredentialWithJson;
  if (typeof credentialApi.parseCreationOptionsFromJSON === 'function') {
    return credentialApi.parseCreationOptionsFromJSON(json);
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
  const credentialApi = PublicKeyCredential as unknown as PublicKeyCredentialWithJson;
  if (typeof credentialApi.parseRequestOptionsFromJSON === 'function') {
    return credentialApi.parseRequestOptionsFromJSON(json);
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

function normalizeAbortOrThrow(error: unknown, signal?: AbortSignal): never {
  if (error instanceof ApiError && error.isAborted) {
    throw error;
  }

  if (error instanceof DOMException && error.name === 'AbortError') {
    throw error;
  }

  if (signal?.aborted || (error instanceof Error && error.name === 'AbortError')) {
    throw new ApiError({
      status: 0,
      code: 'Request.Aborted',
      message: 'Die Anfrage wurde abgebrochen.',
      kind: 'aborted',
      errorType: 'Aborted',
      isRetryable: false,
      isTimeout: false,
      isAborted: true,
      isNetworkError: false,
      cause: error
    });
  }

  throw new Error(extractPasskeyError(error), { cause: error });
}

function extractPasskeyError(error: unknown): string {
  if (error instanceof ApiError) {
    return error.message;
  }

  if (error instanceof DOMException && error.name === 'NotAllowedError') {
    return 'Passkey-Vorgang abgebrochen oder Zeitüberschreitung.';
  }

  return error instanceof Error ? error.message : 'Passkey-Vorgang fehlgeschlagen.';
}

export async function signInWithPasskey(returnUrl?: string, signal?: AbortSignal): Promise<string> {
  if (!window.PublicKeyCredential) {
    throw new Error('Dieser Browser unterstützt keine Passkeys (WebAuthn).');
  }

  try {
    const options = await authApi.requestPasskeyOptions(signal);
    const publicKey = toRequestOptions(options);
    const credential = await navigator.credentials.get({ publicKey, signal });

    if (!(credential instanceof PublicKeyCredential)) {
      throw new Error('Kein Passkey ausgewählt.');
    }

    const loginResponse = await authApi.loginWithPasskey(
      serializeAssertionCredential(credential),
      returnUrl,
      signal
    );

    return loginResponse.redirectUrl;
  } catch (error) {
    normalizeAbortOrThrow(error, signal);
  }
}

export async function registerPasskey(name: string, signal?: AbortSignal): Promise<void> {
  if (!window.PublicKeyCredential) {
    throw new Error('Dieser Browser unterstützt keine Passkeys (WebAuthn).');
  }

  try {
    const options = await authApi.requestPasskeyCreationOptions(signal);
    const publicKey = toCreationOptions(options);
    const credential = await navigator.credentials.create({ publicKey, signal });

    if (!(credential instanceof PublicKeyCredential)) {
      throw new Error('Passkey-Erstellung wurde abgebrochen.');
    }

    await authApi.registerPasskey(serializeAttestationCredential(credential), name, signal);
  } catch (error) {
    normalizeAbortOrThrow(error, signal);
  }
}
