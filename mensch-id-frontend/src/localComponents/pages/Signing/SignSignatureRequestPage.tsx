import { useEffect, useState } from 'react';
import { Alert, Card, Col, Row } from 'react-bootstrap';
import { Link, useParams } from 'react-router-dom';
import { AsyncButton } from '../../../sharedCommonComponents/components/AsyncButton';
import { showErrorAlert } from '../../../sharedCommonComponents/helpers/AlertHelpers';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { loadObject } from '../../../sharedCommonComponents/helpers/LoadingHelpers';
import { sendPostRequest } from '../../../sharedCommonComponents/helpers/StoringHelpers';
import { ReauthenticationPrompt } from '../../components/ReauthenticationPrompt';
import { SignatureDataViewer } from '../../components/Signing/SignatureDataViewer';
import { SignatureRequestDetails } from '../../components/Signing/SignatureRequestDetails';
import { isReauthenticationRequired } from '../../helpers/LoginHelpers';
import { isValidSignatureRequestId, resolveSignatureRequestState, SignSignatureRequestPath } from '../../helpers/SignatureRequestHelpers';
import { SignatureRequestState } from '../../types/enums';
import { ViewModels } from '../../types/viewModels';

interface SignSignatureRequestPageProps {}

export const SignSignatureRequestPage = (props: SignSignatureRequestPageProps) => {

    const { requestId } = useParams();
    const [ request, setRequest ] = useState<ViewModels.SignatureRequestViewModel>();
    const [ isLoading, setIsLoading ] = useState<boolean>(true);
    const [ isNotFound, setIsNotFound ] = useState<boolean>(false);
    const [ loginProviders, setLoginProviders ] = useState<ViewModels.LoginProviderViewModel[]>([]);
    const [ isRecentlyAuthenticated, setIsRecentlyAuthenticated ] = useState<boolean>(false);
    const [ isSigning, setIsSigning ] = useState<boolean>(false);
    const [ isRejecting, setIsRejecting ] = useState<boolean>(false);
    const [ answer, setAnswer ] = useState<SignatureRequestState>();
    const [ isExpired, setIsExpired ] = useState<boolean>(false);
    const isIdValid = isValidSignatureRequestId(requestId);

    useEffect(() => {
        if(!isIdValid) {
            return;
        }
        loadObject<ViewModels.SignatureRequestViewModel>(
            `api/signatureRequests/${requestId}`, {},
            resolveText("SignatureRequest_CouldNotLoad"),
            loadedRequest => {
                setRequest(loadedRequest);
                setIsExpired(new Date(loadedRequest.expiresAt).getTime() <= Date.now());
            },
            async () => setIsNotFound(true),
            () => setIsLoading(false)
        );
        loadObject<ViewModels.LoginProviderViewModel[]>(
            'api/accounts/login-providers', {},
            resolveText("LoginProviders_CouldNotLoad"),
            setLoginProviders
        );
        loadObject<boolean>(
            'api/accounts/is-recently-authenticated', {},
            resolveText("Reauthentication_CouldNotCheck"),
            setIsRecentlyAuthenticated
        );
    }, [ requestId, isIdValid ]);

    const sign = async () => {
        setIsSigning(true);
        await sendPostRequest(
            `api/signatureRequests/${requestId}/sign`, {},
            resolveText("SignatureRequest_CouldNotSign"),
            null,
            async () => setAnswer(SignatureRequestState.Signed),
            async response => {
                if(await isReauthenticationRequired(response)) {
                    setIsRecentlyAuthenticated(false);
                    return;
                }
                showErrorAlert(resolveText("SignatureRequest_CouldNotSign"), await response?.text());
            },
            () => setIsSigning(false)
        );
    };

    const reject = async () => {
        setIsRejecting(true);
        await sendPostRequest(
            `api/signatureRequests/${requestId}/reject`, {},
            resolveText("SignatureRequest_CouldNotReject"),
            null,
            async () => setAnswer(SignatureRequestState.Rejected),
            undefined,
            () => setIsRejecting(false)
        );
    };

    if(!isIdValid || isNotFound) {
        return (<Alert variant='danger'>{resolveText("SignatureRequest_NotFound")}</Alert>);
    }
    if(isLoading || !request) {
        return (<h3>{resolveText("Loading...")}</h3>);
    }
    if(answer) {
        return (
            <>
                <h1>{resolveText("SignatureRequest")}</h1>
                <Alert variant={answer === SignatureRequestState.Signed ? 'success' : 'secondary'}>
                    {answer === SignatureRequestState.Signed ? resolveText("SignatureRequest_SuccessfullySigned") : resolveText("SignatureRequest_SuccessfullyRejected")}
                </Alert>
                <Link to='/challenges'>{resolveText("MyChallenges")}</Link>
            </>
        );
    }
    const isPending = request.state === SignatureRequestState.Pending && !isExpired;

    return (
        <>
            <h1>{resolveText("SignatureRequest")}</h1>
            <p className='lead'>{resolveText("SignSignatureRequest_Text")}</p>
            <Card className='mb-3'>
                <Card.Body>
                    <SignatureRequestDetails request={request} />
                </Card.Body>
            </Card>
            {!isPending
            ? <Alert variant='warning'>
                {isExpired ? resolveText("SignatureRequest_Expired") : resolveSignatureRequestState(request.state)}
            </Alert>
            : <>
                <SignatureDataViewer request={request} />
                <Card className='my-3'>
                    <Card.Body>
                        {isRecentlyAuthenticated
                        ? <Row className='align-items-center'>
                            <Col>
                                <AsyncButton
                                    size='lg'
                                    variant='success'
                                    onClick={sign}
                                    isExecuting={isSigning}
                                    disabled={isRejecting}
                                    activeText={resolveText("SignatureRequest_Sign")}
                                    executingText={resolveText("SignatureRequest_Signing")}
                                />
                            </Col>
                            <Col xs='auto'>
                                <AsyncButton
                                    variant='danger'
                                    onClick={reject}
                                    isExecuting={isRejecting}
                                    disabled={isSigning}
                                    activeText={resolveText("SignatureRequest_Reject")}
                                    executingText={resolveText("Submitting...")}
                                />
                            </Col>
                        </Row>
                        : <>
                            <ReauthenticationPrompt
                                availableExternalProviders={loginProviders}
                                returnPath={`${SignSignatureRequestPath}${requestId}`}
                                onReauthenticated={() => setIsRecentlyAuthenticated(true)}
                            />
                            <div className='mt-3'>
                                <AsyncButton
                                    variant='outline-danger'
                                    onClick={reject}
                                    isExecuting={isRejecting}
                                    activeText={resolveText("SignatureRequest_Reject")}
                                    executingText={resolveText("Submitting...")}
                                />
                            </div>
                        </>}
                    </Card.Body>
                </Card>
            </>}
        </>
    );

};
export default SignSignatureRequestPage;
