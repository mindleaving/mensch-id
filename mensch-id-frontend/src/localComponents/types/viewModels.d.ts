import { Models } from './models.d';
import * as Enums from './enums';

export namespace ViewModels {
    interface AdminAssignerViewModel {
        id: string;
        username: string;
        name: string;
        contact: Models.Contact;
        logoId: string;
        isActivated: boolean;
        assignedProfileCount: number;
    }
    interface AssignerAccountViewModel extends ViewModels.IUserViewModel {
        accountId: string;
        name: string;
        logoId?: string;
        logoImageType?: string;
        contactInformation: Models.Contact;
        preferedLanguage: Enums.Language;
    }
    interface IUserViewModel {
        userType: Enums.UserType;
    }
    interface LoginProviderViewModel {
        id: string;
        displayName: string;
    }
    interface NewProfileViewModel {
        idCandidates: string[];
    }
    interface ProfileViewModel extends ViewModels.IUserViewModel {
        id: string;
        loginProviders: string[];
        verifications: Models.Verification[];
    }
    interface PublicSigningKeyViewModel {
        keyId: string;
        personId: string;
        status: Enums.SigningKeyStatus;
        validSinceUtc: string;
        validUntilUtc?: string | null;
        algorithm: string;
        publicKeyPem: string;
    }
    interface ServiceChallengeViewModel {
        id: string;
        serviceDisplayName: string;
        serviceContactInformation: string;
        description: string;
        state: Enums.ServiceChallengeState;
        createdTimestamp: string;
        expiresAt: string;
    }
    interface SessionViewModel {
        id: string;
        type: Enums.SessionType;
        clientName: string;
        userAgent: string;
        createdTimestamp?: string | null;
        lastActivityTimestamp?: string | null;
        isCurrent: boolean;
    }
    interface SignatureRequestViewModel {
        id: string;
        submitterName: string;
        description: string;
        filename: string;
        mimeType: string;
        sha512: string;
        dataSize: number;
        state: Enums.SignatureRequestState;
        createdTimestamp: string;
        expiresAt: string;
        isViewable: boolean;
    }
    interface SignedAssignerControlledProfile extends Models.AssignerControlledProfile {
        timestamp: string;
        signature: string;
    }
}
