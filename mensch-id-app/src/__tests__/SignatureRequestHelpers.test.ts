import {
    buildSignatureRequestRoute,
    formatDataSize,
    getAnswerPath,
    isValidSignatureRequestId,
    parseSignatureRequestLink,
    parseSignatureRequestPath
} from '../helpers/SignatureRequestHelpers';
import { resolveSystemPath } from '../helpers/LinkingHelpers';
import { SignatureRequestState } from '../types/enums';

const ValidRequestId = '3f2b8c1e-4d5a-4b6c-9e7f-0a1b2c3d4e5f';

describe('SignatureRequestHelpers', () => {
    it('validates request IDs', () => {
        expect(isValidSignatureRequestId(ValidRequestId)).toBe(true);
        expect(isValidSignatureRequestId(ValidRequestId.toUpperCase())).toBe(true);
        expect(isValidSignatureRequestId('not-a-guid')).toBe(false);
        expect(isValidSignatureRequestId(undefined)).toBe(false);
    });

    it('parses valid signature request links', () => {
        expect(parseSignatureRequestLink(`menschid://signature-request/${ValidRequestId}`)).toBe(ValidRequestId);
        expect(parseSignatureRequestLink(` menschid://signature-request/${ValidRequestId}/ `)).toBe(ValidRequestId);
    });

    it('rejects invalid signature request links', () => {
        expect(parseSignatureRequestLink(undefined)).toBeUndefined();
        expect(parseSignatureRequestLink('menschid://signature-request/invalid')).toBeUndefined();
        expect(parseSignatureRequestLink(`menschid://service-challenge/${ValidRequestId}`)).toBeUndefined();
    });

    it('parses signature request paths', () => {
        expect(parseSignatureRequestPath(`/signature-request/${ValidRequestId}`)).toBe(ValidRequestId);
        expect(parseSignatureRequestPath(`signature-request/${ValidRequestId}?x=1`)).toBe(ValidRequestId);
        expect(parseSignatureRequestPath('/signature-request/invalid')).toBeUndefined();
    });

    it('resolves deep links to the signature request screen', () => {
        const expectedRoute = buildSignatureRequestRoute(ValidRequestId);
        expect(resolveSystemPath(`menschid://signature-request/${ValidRequestId}`, false)).toBe(expectedRoute);
        expect(resolveSystemPath(`/signature-request/${ValidRequestId}`, true)).toBe(expectedRoute);
    });

    it('maps answers to API paths', () => {
        expect(getAnswerPath(SignatureRequestState.Signed)).toBe('sign');
        expect(getAnswerPath(SignatureRequestState.Rejected)).toBe('reject');
        expect(() => getAnswerPath(SignatureRequestState.Pending)).toThrow();
    });

    it('formats data sizes', () => {
        expect(formatDataSize(500)).toBe('500 B');
        expect(formatDataSize(2048)).toBe('2.0 KB');
        expect(formatDataSize(16 * 1024 * 1024)).toBe('16.0 MB');
    });
});
