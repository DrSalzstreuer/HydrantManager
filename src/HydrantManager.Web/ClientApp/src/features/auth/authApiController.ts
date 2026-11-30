import { BaseApiController } from '@core/api';
import { httpClient, type HttpClient } from '@core/http';

export interface PasskeyLoginResponse {
  redirectUrl: string;
}

export interface PasskeyRegistrationResponse {
  succeeded: boolean;
}

export interface JsonCredentialDescriptor {
  id: string;
  type: PublicKeyCredentialType;
  transports?: AuthenticatorTransport[];
}

export interface JsonCreationOptions {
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

export interface JsonRequestOptions {
  challenge: string;
  timeout?: number;
  rpId?: string;
  allowCredentials?: JsonCredentialDescriptor[];
  userVerification?: UserVerificationRequirement;
  extensions?: AuthenticationExtensionsClientInputs;
}

/**
 * API-Controller fuer WebAuthn-/Passkey-Endpunkte unter /Account und /Account/Manage.
 */
export class AuthApiController extends BaseApiController {
  public constructor(basePath = '/Account', client: HttpClient = httpClient) {
    super(basePath, client);
  }

  public requestPasskeyOptions(signal?: AbortSignal): Promise<JsonRequestOptions> {
    return this.post<JsonRequestOptions>('PasskeyRequestOptions', undefined, {
      signal,
      suppressErrorNotification: true
    });
  }

  public loginWithPasskey(
    credentialJson: string,
    returnUrl?: string,
    signal?: AbortSignal
  ): Promise<PasskeyLoginResponse> {
    return this.post<PasskeyLoginResponse>(
      'PasskeyLogin',
      { credentialJson, returnUrl },
      { signal, suppressErrorNotification: true }
    );
  }

  public requestPasskeyCreationOptions(signal?: AbortSignal): Promise<JsonCreationOptions> {
    return this.post<JsonCreationOptions>('Manage/PasskeyCreationOptions', undefined, {
      signal,
      suppressErrorNotification: true
    });
  }

  public registerPasskey(
    credentialJson: string,
    name: string,
    signal?: AbortSignal
  ): Promise<PasskeyRegistrationResponse> {
    return this.post<PasskeyRegistrationResponse>(
      'Manage/RegisterPasskey',
      { credentialJson, name },
      { signal, suppressErrorNotification: true }
    );
  }
}

export const authApi = new AuthApiController();
