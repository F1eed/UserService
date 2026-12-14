import { check } from 'k6';
import { Counter } from 'k6/metrics';
import grpc from 'k6/net/grpc';

const usersProto = '../src/service/Presentation/UserService.Presentation.Grpc/Protos/users.proto';
const batchCreate = open(usersProto).includes('repeated UserEntry Entries');
const client = new grpc.Client();
client.load([], usersProto);

const reader = new grpc.Client();
reader.load([], '../src/reader/RateLimiter.Reader.Presentation.Grpc/Protos/reader.proto');

const route = '/users.UserService/GetUserController';
const fastUserId = '900001';
const slowUserId = '900002';
const fixtureOwnerId = '900003';
const blocked = new Counter('fast_user_blocked');
const accepted = new Counter('slow_user_accepted');
let connected = false;

export const options = {
    scenarios: {
        fast_user: {
            executor: 'constant-arrival-rate',
            exec: 'fastUser',
            rate: 120,
            timeUnit: '1m',
            duration: '1m',
            preAllocatedVUs: 2,
        },
        slow_user: {
            executor: 'constant-arrival-rate',
            exec: 'slowUser',
            rate: 12,
            timeUnit: '1m',
            duration: '1m',
            preAllocatedVUs: 1,
        },
    },
    thresholds: {
        checks: ['rate==1'],
        dropped_iterations: ['count==0'],
        fast_user_blocked: ['count>0'],
        slow_user_accepted: ['count>0'],
    },
};

export function setup() {
    reader.connect('127.0.0.1:5213', { plaintext: true, timeout: '5s' });
    try {
        const limits = reader.invoke('reader.Reader/GetAllLimits', {});
        if (limits.status !== grpc.StatusOK || !limits.message?.limits?.some((limit) =>
            limit.route === route && limit.requestsPerMinute === 20)) {
            throw new Error('Reader must see the 20 RPM rule. Run k6-rate-limit-setup.js and start or restart Reader.');
        }
    } finally {
        reader.close();
    }

    connect();
    try {
        const anonymous = client.invoke(route, { id: 0 }, { timeout: '5s' });
        if (anonymous.status !== grpc.StatusUnauthenticated) {
            throw new Error('UserApi is not checking user_id metadata. Restart the UserApi built with the rate-limit interceptors.');
        }

        const entry = {
            login: `k6-limit-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`,
            password: 'k6-test-password',
            name: 'K6',
            surname: 'RateLimit',
        };
        const request = batchCreate ? { Entries: [entry] } : { Entry: entry };
        const created = client.invoke('users.UserService/CreateUsersController', request, metadata(fixtureOwnerId));
        const user = batchCreate ? created.message?.users?.[0] : created.message?.user;
        if (created.status !== grpc.StatusOK || !user?.id) {
            throw new Error(`Could not create the test record: ${created.error?.message ?? created.status}`);
        }

        const id = user.id;
        if (getUser(id, fastUserId).status !== grpc.StatusOK || getUser(id, slowUserId).status !== grpc.StatusOK) {
            client.invoke('users.UserService/DeleteUserController', { id }, metadata(fixtureOwnerId));
            throw new Error('Both callers must be accepted at the start. Use fresh user_id values or wait for the Redis ban to expire.');
        }

        console.log('Start the Kafka generator workers now: add 900001 /users.UserService/GetUserController 120 and add 900002 /users.UserService/GetUserController 12');
        return { id };
    } finally {
        client.close();
        connected = false;
    }
}

export function fastUser({ id }) {
    const response = getUser(id, fastUserId);
    blocked.add(response.status === grpc.StatusResourceExhausted ? 1 : 0);
    check(response, {
        'fast user receives OK or ResourceExhausted': (result) =>
            result.status === grpc.StatusOK || result.status === grpc.StatusResourceExhausted,
    });
}

export function slowUser({ id }) {
    const response = getUser(id, slowUserId);
    accepted.add(response.status === grpc.StatusOK ? 1 : 0);
    check(response, { 'slow user receives OK': (result) => result.status === grpc.StatusOK });
}

function connect() {
    if (!connected) {
        client.connect('127.0.0.1:5104', { plaintext: true, timeout: '5s' });
        connected = true;
    }
}

function metadata(userId) {
    return { metadata: { user_id: userId }, timeout: '5s' };
}

function getUser(id, userId) {
    connect();
    return client.invoke(route, { id }, metadata(userId));
}
