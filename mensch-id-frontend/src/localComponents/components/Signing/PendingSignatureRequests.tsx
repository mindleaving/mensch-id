import { useEffect, useState } from 'react';
import { Alert, ListGroup } from 'react-bootstrap';
import { Link } from 'react-router-dom';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { loadObject } from '../../../sharedCommonComponents/helpers/LoadingHelpers';
import { formatDateTime } from '../../helpers/Formatter';
import { SignSignatureRequestPath } from '../../helpers/SignatureRequestHelpers';
import { ViewModels } from '../../types/viewModels';

interface PendingSignatureRequestsProps {}

export const PendingSignatureRequests = (props: PendingSignatureRequestsProps) => {

    const [ requests, setRequests ] = useState<ViewModels.SignatureRequestViewModel[]>([]);
    const [ isLoading, setIsLoading ] = useState<boolean>(true);

    useEffect(() => {
        loadObject<ViewModels.SignatureRequestViewModel[]>(
            'api/signatureRequests', {},
            resolveText("SignatureRequests_CouldNotLoad"),
            setRequests,
            undefined,
            () => setIsLoading(false)
        );
    }, []);

    if(isLoading) {
        return (<Alert variant='light'>{resolveText("Loading...")}</Alert>);
    }
    if(requests.length === 0) {
        return (<Alert variant='light'>{resolveText("SignatureRequests_NoPending")}</Alert>);
    }

    return (
        <ListGroup>
            {requests.map(request => (
                <ListGroup.Item
                    key={request.id}
                    action
                    as={Link}
                    to={`${SignSignatureRequestPath}${request.id}`}
                >
                    <div className='d-flex justify-content-between'>
                        <strong>{request.submitterName ?? resolveText("SignatureRequest_AnonymousSubmitter")}</strong>
                        <small>{resolveText("SignatureRequest_ExpiresAt")}: {formatDateTime(new Date(request.expiresAt))}</small>
                    </div>
                    <div className='text-truncate'>{request.description}</div>
                    {request.filename ? <small className='text-muted'>{request.filename}</small> : null}
                </ListGroup.Item>
            ))}
        </ListGroup>
    );

};
