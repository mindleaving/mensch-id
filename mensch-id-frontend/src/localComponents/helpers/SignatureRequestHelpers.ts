import { apiClient } from '../../sharedCommonComponents/communication/ApiClient';
import { resolveText } from '../../sharedCommonComponents/helpers/Globalizer';
import { SignatureDataPreviewType } from '../types/frontendEnums';
import { SignatureRequestState, SignatureVerificationStatus, SigningKeyStatus } from '../types/enums';

export const SignatureRequestAppLinkPrefix = 'menschid://signature-request/';
export const SignatureRequestStatusPath = '/signature-requests/';
export const SignSignatureRequestPath = '/sign/';
export const MaxSignatureDataSize = 16 * 1024 * 1024;

const GuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export const isValidSignatureRequestId = (requestId: string | undefined): boolean => {
    return !!requestId && GuidPattern.test(requestId);
};

export const buildSignatureRequestLink = (requestId: string): string => {
    return `${window.location.origin}${SignatureRequestStatusPath}${requestId}`;
};

export const buildSignatureRequestAppLink = (requestId: string): string => {
    return `${SignatureRequestAppLinkPrefix}${requestId}`;
};

export const buildSignatureDownloadUrl = (requestId: string): string => {
    return apiClient.instance!.buildUrl(`api/signatureRequests/${requestId}/signature`);
};

export const buildSigningKeyUrl = (keyId: string): string => {
    return apiClient.instance!.buildUrl(`api/signingKeys/${keyId}`);
};

export const postMultipartForm = async (apiPath: string, formData: FormData): Promise<Response> => {
    return await apiClient.instance!.post(apiPath, formData, {}, {
        contentType: undefined,
        stringifyBody: false,
        handleError: false
    });
};

export const loadSignatureRequestData = async (requestId: string, download: boolean): Promise<Blob> => {
    const response = await apiClient.instance!.get(
        `api/signatureRequests/${requestId}/data`,
        { download: download ? 'true' : 'false' }
    );
    return await response.blob();
};

export const saveBlob = (blob: Blob, filename: string) => {
    const objectUrl = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = objectUrl;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(objectUrl);
};

export const formatDataSize = (sizeInBytes: number): string => {
    if(sizeInBytes < 1024) {
        return `${sizeInBytes} B`;
    }
    if(sizeInBytes < 1024 * 1024) {
        return `${(sizeInBytes / 1024).toFixed(1)} KB`;
    }
    return `${(sizeInBytes / (1024 * 1024)).toFixed(1)} MB`;
};

export const getPreviewType = (mimeType: string | undefined, filename: string | undefined): SignatureDataPreviewType | undefined => {
    const effectiveType = (mimeType ?? '').split(';')[0].trim().toLowerCase();
    if(effectiveType) {
        if(effectiveType === 'application/pdf') {
            return SignatureDataPreviewType.Pdf;
        }
        if([ 'image/png', 'image/jpeg', 'image/gif', 'image/webp' ].includes(effectiveType)) {
            return SignatureDataPreviewType.Image;
        }
        if([ 'text/plain', 'text/csv', 'text/markdown' ].includes(effectiveType)) {
            return SignatureDataPreviewType.Text;
        }
        return undefined;
    }
    const extension = (filename ?? '').split('.').pop()?.toLowerCase();
    switch(extension) {
        case 'pdf':
            return SignatureDataPreviewType.Pdf;
        case 'png':
        case 'jpg':
        case 'jpeg':
        case 'gif':
        case 'webp':
            return SignatureDataPreviewType.Image;
        case 'txt':
        case 'csv':
        case 'md':
            return SignatureDataPreviewType.Text;
        default:
            return undefined;
    }
};

export const resolveSignatureRequestState = (state: SignatureRequestState): string => {
    switch(state) {
        case SignatureRequestState.Pending:
            return resolveText('SignatureRequestState_Pending');
        case SignatureRequestState.Signed:
            return resolveText('SignatureRequestState_Signed');
        case SignatureRequestState.Rejected:
            return resolveText('SignatureRequestState_Rejected');
        default:
            return state;
    }
};

export const resolveSignatureVerificationStatus = (status: SignatureVerificationStatus): string => {
    switch(status) {
        case SignatureVerificationStatus.Valid:
            return resolveText('SignatureVerificationStatus_Valid');
        case SignatureVerificationStatus.InvalidToken:
            return resolveText('SignatureVerificationStatus_InvalidToken');
        case SignatureVerificationStatus.UnknownKey:
            return resolveText('SignatureVerificationStatus_UnknownKey');
        case SignatureVerificationStatus.InvalidSignature:
            return resolveText('SignatureVerificationStatus_InvalidSignature');
        case SignatureVerificationStatus.HashMismatch:
            return resolveText('SignatureVerificationStatus_HashMismatch');
        case SignatureVerificationStatus.OutsideKeyValidity:
            return resolveText('SignatureVerificationStatus_OutsideKeyValidity');
        default:
            return status;
    }
};

export const resolveSigningKeyStatus = (status: SigningKeyStatus): string => {
    switch(status) {
        case SigningKeyStatus.Active:
            return resolveText('SigningKeyStatus_Active');
        case SigningKeyStatus.Archived:
            return resolveText('SigningKeyStatus_Archived');
        case SigningKeyStatus.Compromised:
            return resolveText('SigningKeyStatus_Compromised');
        default:
            return status;
    }
};
