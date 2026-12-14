import { WebsiteBaseUrl } from './ConfigurationHelpers';
import { SignatureRequestState } from '../types/enums';

export const SignatureRequestLinkPrefix = 'menschid://signature-request/';
export const SignatureRequestRoute = '/signature-request';

const SignatureRequestIdPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const SignatureRequestPathPattern = /^\/*signature-request\/([^/?#]+)\/?$/i;

export const isValidSignatureRequestId = (requestId: string | null | undefined): boolean => {
    return !!requestId && SignatureRequestIdPattern.test(requestId);
};

export const parseSignatureRequestLink = (link: string | null | undefined): string | undefined => {
    if(!link) {
        return undefined;
    }
    const trimmedLink = link.trim();
    if(!trimmedLink.toLowerCase().startsWith(SignatureRequestLinkPrefix)) {
        return undefined;
    }
    const requestId = trimmedLink.substring(SignatureRequestLinkPrefix.length).replace(/\/+$/, '');
    return isValidSignatureRequestId(requestId) ? requestId : undefined;
};

export const parseSignatureRequestPath = (path: string): string | undefined => {
    const withoutQuery = path.split(/[?#]/)[0];
    const match = SignatureRequestPathPattern.exec(withoutQuery);
    if(!match) {
        return undefined;
    }
    return isValidSignatureRequestId(match[1]) ? match[1] : undefined;
};

export const buildSignatureRequestRoute = (requestId: string): `${typeof SignatureRequestRoute}?id=${string}` => {
    return `${SignatureRequestRoute}?id=${requestId}`;
};

export const buildSignatureRequestWebsiteUrl = (requestId: string): string => {
    return `${WebsiteBaseUrl}/sign/${requestId}`;
};

export const getAnswerPath = (answer: SignatureRequestState): string => {
    switch(answer) {
        case SignatureRequestState.Signed:
            return 'sign';
        case SignatureRequestState.Rejected:
            return 'reject';
        default:
            throw new Error(`Cannot answer signature request with state '${answer}'`);
    }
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

export const formatExpiryTime = (expiresAt: string): string => {
    return new Date(expiresAt).toLocaleString(undefined, { dateStyle: 'short', timeStyle: 'short' });
};
