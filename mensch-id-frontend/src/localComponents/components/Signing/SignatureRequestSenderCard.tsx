import { Card, Col, Row } from 'react-bootstrap';
import QRCode from 'react-qr-code';
import { CopyButton } from '../../../sharedCommonComponents/components/CopyButton';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { Models } from '../../types/models';
import { SignatureRequestStatusCard } from './SignatureRequestStatusCard';

interface SignatureRequestSenderCardProps {
    creationResponse: Models.Signing.SignatureRequestCreationResponse;
}

export const SignatureRequestSenderCard = (props: SignatureRequestSenderCardProps) => {

    const { creationResponse } = props;

    return (
        <>
            <Card className='my-3'>
                <Card.Header>{resolveText("SignatureRequest_Created")}</Card.Header>
                <Card.Body>
                    <Row className='mb-3'>
                        <Col>
                            <h5>{resolveText("Challenge_ID")}</h5>
                            <div><small>{resolveText("SignatureRequest_ID_Description")}</small></div>
                        </Col>
                        <Col className='d-flex align-items-center gap-2'>
                            <code className='text-break'>{creationResponse.challengeId}</code>
                            <CopyButton value={creationResponse.challengeId} size="sm" />
                        </Col>
                    </Row>
                    <Row className='align-items-center'>
                        <Col>
                            <h5>{resolveText("Challenge_QrCode")}</h5>
                            <div><small>{resolveText("SignatureRequest_QrCode_Description")}</small></div>
                        </Col>
                        <Col>
                            <QRCode value={creationResponse.appLink} size={160} />
                        </Col>
                    </Row>
                </Card.Body>
            </Card>
            <SignatureRequestStatusCard requestId={creationResponse.challengeId} />
        </>
    );

};
