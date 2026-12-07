import { check } from 'k6';
import grpc from 'k6/net/grpc';

const client = new grpc.Client();
client.load([], '../src/service/Presentation/UserService.Presentation.Grpc/Protos/users.proto');

export const options = {
    scenarios: {
        users: {
            executor: 'ramping-arrival-rate',
            startRate: 5,
            timeUnit: '1s',
            preAllocatedVUs: 40,
            maxVUs: 150,
            stages: [
                { duration: '30s', target: 15 },
                { duration: '1m', target: 30 },
                { duration: '1m', target: 60 },
                { duration: '30s', target: 60 },
                { duration: '15s', target: 0 },
            ],
        },
    },
    thresholds: {
        checks: ['rate>=0.99'],
        dropped_iterations: ['count==0'],
    },
};

let connected = false;

export default function () {
    if (!connected) {
        client.connect('127.0.0.1:5104', { plaintext: true, timeout: '5s' });
        connected = true;
    }

    const name = `k6-user-${__VU}`;
    const login = `${name}-${Date.now()}-${__ITER}`;
    const params = { metadata: { user_id: String(800000 + __VU) } };

    const created = client.invoke('users.UserService/CreateUsersController', {
        Entry: { login, password: 'k6-test-password', name, surname: 'Before' },
    }, params);
    if (!check(created, {
        'CreateUser returned an ID': (response) => response?.status === grpc.StatusOK && Boolean(response.message?.user?.id),
    })) {
        return;
    }

    const id = created.message.user.id;
    try {
        const found = client.invoke('users.UserService/GetUserController', { id }, params);
        check(found, { 'GetUser returned the user': (response) => response?.status === grpc.StatusOK && response.message?.user?.id === id });

        const updated = client.invoke('users.UserService/UpdateUserController', { id, surname: 'After' }, params);
        check(updated, { 'UpdateUser succeeded': (response) => response?.status === grpc.StatusOK });

        const users = client.invoke('users.UserService/GetUsersController', { name, surname: 'After' }, params);
        check(users, {
            'GetUsers found the updated user': (response) => response?.status === grpc.StatusOK &&
                Boolean(response.message?.users?.some((user) => user.id === id)),
        });
    } finally {
        const deleted = client.invoke('users.UserService/DeleteUserController', { id }, params);
        check(deleted, { 'DeleteUser succeeded': (response) => response?.status === grpc.StatusOK });
    }
}
