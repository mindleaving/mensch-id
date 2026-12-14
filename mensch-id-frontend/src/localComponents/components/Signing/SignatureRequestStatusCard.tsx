import { useCallback, useEffect, useState } from 'react';
import { Alert, Button, Card, Col, Row } from 'react-bootstrap';
import { Link } from 'react-router-dom';
import { AsyncButton } from '../../../sharedCommonComponents/components/AsyncButton';
import { CopyButton } from '../../../sharedCommonComponents/components/CopyButton';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { loadObject } from '../../../sharedCommonComponents/helpers/LoadingHelpers';
import { formatDateTime } from '../../helpers/Formatter';
import { buildSignatureDownloadUrl, buildSignatureRequestLink, resolveSignatureRequestState } from '../../helpers/SignatureRequestHelpers';
import { ServiceChallengeResultStatus, SignatureRequestState } from '../../types/enums';
import { Models } from '../../types/models';

interface SignatureRequestStatusCardProps {
    requestId: string;
}

export const SignatureRequestStatusCard = (props: SignatureRequestStatusCardProps) => {

    const { requestId } = props;
    const [ result, setResult ] = useState<Models.Signing.SignatureRequestResult>();
    const [ isLoading, setIsLoading ] = useState<boolean>(true);
    const requestLink = buildSignatureRequestLink(requestId);

    const fetchResult = useCallback(async () => {
        await loadObject<Models.Signing.SignatureRequestResult>(
            `api/signatureRequests/${requestId}/result`, {},
            resolveText("SignatureRequest_CouldNotLoadStatus"),
            setResult,
            undefined,
            () => setIsLoading(false)
        );
    }, [ requestId ]);

    useEffect(() => {
        fetchResult();
    }, [ fetchResult ]);

    const refreshResult = async () => {
        setIsLoading(true);
        await fetchResult();
    };

    let statusText = resolveText("Loading...");
    if(result) {
        statusText = result.status === ServiceChallengeResultStatus.Expired
            ? resolveText("SignatureRequest_Expired")
            : resolveSignatureRequestState(result.state);
    }

    return (
        <Card className='my-3'>
            <Card.Header>{resolveText("SignatureRequest_Status")}</Card.Header>
            <Card.Body>
                <Row className='mb-3'>
                    <Col>
                        <h5>{resolveText("SignatureRequest_RequestLink")}</h5>
                        <div><small>{resolveText("SignatureRequest_RequestLink_Description")}</small></div>
                    </Col>
                    <Col className='d-flex align-items-center gap-2'>
                        <code className='text-break'>{requestLink}</code>
                        <CopyButton value={requestLink} size="sm" />
                    </Col>
                </Row>
                <Row className='mb-3 align-items-center'>
                    <Col><h5>{resolveText("SignatureRequest_Status")}</h5></Col>
                    <Col>
                        <strong>{statusText}</strong>
                        {result
                        ? <div><small>{resolveText("SignatureRequest_ExpiresAt")}: {formatDateTime(new Date(result.expiresAt))}</small></div>
                        : null}
                    </Col>
                </Row>
                {result?.state === SignatureRequestState.Signed
                ? <Alert variant='success'>
                    <div className='mb-2'>{resolveText("SignatureRequest_SignedText")}</div>
                    <div className='d-flex gap-2'>
                        <Button href={buildSignatureDownloadUrl(requestId)}>{resolveText("SignatureRequest_DownloadSignature")}</Button>
                        <Link className='btn btn-outline-primary' to='/verify-signature'>{resolveText("VerifySignature")}</Link>
                    </div>
                </Alert>
                : null}
                {result?.state === SignatureRequestState.Rejected
                ? <Alert variant='danger'>{resolveText("SignatureRequest_RejectedText")}</Alert>
                : null}
                <AsyncButton
                    variant='outline-secondary'
                    onClick={refreshResult}
                    isExecuting={isLoading}
                    activeText={resolveText("SignatureRequest_RefreshStatus")}
                    executingText={resolveText("Loading...")}
                />
            </Card.Body>
        </Card>
    );

};
