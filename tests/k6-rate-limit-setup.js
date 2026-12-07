import { check } from 'k6';
import grpc from 'k6/net/grpc';

const writer = new grpc.Client();
writer.load([], '../src/writer/RateLimiter.Writer.Presentation.Grpc/Protos/writer.proto');

const route = '/users.UserService/GetUserController';
const requestsPerMinute = 20;

export const options = {
    vus: 1,
    iterations: 1,
    thresholds: { checks: ['rate==1'] },
};

export default function () {
    writer.connect('127.0.0.1:5218', { plaintext: true, timeout: '5s' });
    try {
        const existing = writer.invoke('writer.Writer/GetLimitByRouteController', { route });
        if (existing.status === grpc.StatusNotFound) {
            writer.invoke('writer.Writer/CreateLimitController', { rateLimit: { route, requestsPerMinute } });
        } else if (existing.status === grpc.StatusOK && existing.message.rateLimit.requestsPerMinute !== requestsPerMinute) {
            writer.invoke('writer.Writer/UpdateLimitController', { route, requestsPerMinute });
        }

        const saved = writer.invoke('writer.Writer/GetLimitByRouteController', { route });
        check(saved, {
            'Writer stores a limit of 20 RPM for GetUser': (response) => response?.status === grpc.StatusOK &&
                response.message?.rateLimit?.requestsPerMinute === requestsPerMinute,
        });
    } finally {
        writer.close();
    }
}
