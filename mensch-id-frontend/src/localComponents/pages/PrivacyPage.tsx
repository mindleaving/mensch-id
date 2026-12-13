import { resolveText } from '../../sharedCommonComponents/helpers/Globalizer';
import { PrivacyPolicyEn } from '../components/PrivacyPolicy/PrivacyPolicy_EN';

export const PrivacyPage = () => {

    return (
        <>
            <h1>{resolveText("Privacy")}</h1>
            <PrivacyPolicyEn />
        </>
    );

}
export default PrivacyPage;
