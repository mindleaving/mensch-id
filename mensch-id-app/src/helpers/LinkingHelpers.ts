import { buildServiceChallengeRoute, parseServiceChallengeLink, parseServiceChallengePath } from './ServiceChallengeHelpers';
import { buildSignatureRequestRoute, parseSignatureRequestLink, parseSignatureRequestPath } from './SignatureRequestHelpers';

const AuthRedirectPaths = [ '/auth/callback', '/auth/logout', '/app/auth/callback', '/app/auth/logout' ];

const extractPath = (pathOrUrl: string): string => {
    const withoutHost = pathOrUrl.replace(/^https?:\/\/[^/?#]*/i, '');
    const withoutScheme = withoutHost.replace(/^[a-z][a-z0-9+.-]*:\/*/i, '/');
    const pathEnd = withoutScheme.search(/[?#]/);
    const path = pathEnd >= 0 ? withoutScheme.substring(0, pathEnd) : withoutScheme;
    return path.startsWith('/') ? path : `/${path}`;
};

export const isAuthRedirect = (pathOrUrl: string): boolean => {
    const path = extractPath(pathOrUrl).replace(/\/+$/, '').toLowerCase();
    return AuthRedirectPaths.includes(path);
};

const resolveServiceChallengePath = (pathOrUrl: string): string | undefined => {
    const challengeId = parseServiceChallengeLink(pathOrUrl) ?? parseServiceChallengePath(pathOrUrl);
    return challengeId ? buildServiceChallengeRoute(challengeId) : undefined;
};

const resolveSignatureRequestPath = (pathOrUrl: string): string | undefined => {
    const requestId = parseSignatureRequestLink(pathOrUrl) ?? parseSignatureRequestPath(pathOrUrl);
    return requestId ? buildSignatureRequestRoute(requestId) : undefined;
};

export const resolveSystemPath = (
    pathOrUrl: string,
    isInitial: boolean
): string | null => {
    const serviceChallengePath = resolveServiceChallengePath(pathOrUrl);
    if(serviceChallengePath) {
        return serviceChallengePath;
    }
    const signatureRequestPath = resolveSignatureRequestPath(pathOrUrl);
    if(signatureRequestPath) {
        return signatureRequestPath;
    }
    if(!isAuthRedirect(pathOrUrl)) {
        return pathOrUrl;
    }
    return isInitial ? '/' : null;
};
