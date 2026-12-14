import { Alert } from 'react-bootstrap';
import { useParams } from 'react-router-dom';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { SignatureRequestStatusCard } from '../../components/Signing/SignatureRequestStatusCard';
import { isValidSignatureRequestId } from '../../helpers/SignatureRequestHelpers';

interface SignatureRequestStatusPageProps {}

export const SignatureRequestStatusPage = (props: SignatureRequestStatusPageProps) => {

    const { requestId } = useParams();

    if(!requestId || !isValidSignatureRequestId(requestId)) {
        return (<Alert variant='danger'>{resolveText("SignatureRequest_NotFound")}</Alert>);
    }

    return (
        <>
            <h1>{resolveText("SignatureRequest")}</h1>
            <SignatureRequestStatusCard requestId={requestId} />
        </>
    );

};
export default SignatureRequestStatusPage;
